using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Seo;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LocalBusinessDirectory.Infrastructure.Repositories;

/// <summary>Implementación de <see cref="IEmailRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class EmailRepository(AppDbContext db) : EfRepository<EmailMessage>(db), IEmailRepository
{
    /// <summary>Plazo de la reserva: si la instancia cae a mitad del envío, el correo vuelve a estar disponible después.</summary>
    public static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);

    /// <inheritdoc />
    public async Task<IReadOnlyList<EmailMessage>> ClaimDueAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default)
    {
        // Reserva atómica: las filas bloqueadas por otro despachador se saltan (SKIP LOCKED) y las reservadas aquí
        // corren su próximo intento al final del plazo, de modo que ninguna otra ejecución las toma mientras se envían.
        var leaseUntil = utcNow.Add(LeaseDuration);
        var pending = (int)EmailStatus.Pending;
        return await Db.EmailMessages.FromSqlInterpolated($"""
            UPDATE email_messages SET next_attempt_at = {leaseUntil}
            WHERE id IN (
                SELECT id FROM email_messages
                WHERE status = {pending} AND next_attempt_at <= {utcNow}
                ORDER BY created_at
                LIMIT {take}
                FOR UPDATE SKIP LOCKED)
            RETURNING *
            """).ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Implementación de <see cref="IAnalyticsRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class AnalyticsRepository(AppDbContext db) : IAnalyticsRepository
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <inheritdoc />
    public void Add(BusinessEvent businessEvent) => _db.BusinessEvents.Add(businessEvent);

    /// <inheritdoc />
    public void AddRange(IEnumerable<BusinessEvent> events) => _db.BusinessEvents.AddRange(events);

    /// <inheritdoc />
    public Task<bool> ExistsSinceAsync(Guid businessId, BusinessEventType type, string visitorHash, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
        _db.BusinessEvents.AnyAsync(e => e.BusinessId == businessId && e.Type == type && e.VisitorHash == visitorHash && e.OccurredAt >= sinceUtc, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<BusinessEventType, int>> GetTotalsAsync(Guid businessId, DateTime fromUtc, CancellationToken cancellationToken = default)
    {
        var rows = await _db.BusinessEvents.AsNoTracking().Where(e => e.BusinessId == businessId && e.OccurredAt >= fromUtc)
            .GroupBy(e => e.Type).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(cancellationToken).ConfigureAwait(false);
        return Enum.GetValues<BusinessEventType>().ToDictionary(t => t, t => rows.FirstOrDefault(r => r.Key == t)?.Count ?? 0);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DailyCount>> GetDailyAsync(Guid? businessId, IReadOnlyCollection<BusinessEventType> types, DateTime fromUtc, CancellationToken cancellationToken = default)
    {
        var typeValues = types.Select(t => (int)t).ToArray();
        return Daily(businessId is { } id
            ? _db.Database.SqlQuery<DayRow>($"""
                SELECT (occurred_at AT TIME ZONE {ColombiaTime.IanaId})::date AS "Day", count(*)::int AS "Count"
                FROM business_events WHERE business_id = {id} AND type = ANY({typeValues}) AND occurred_at >= {fromUtc}
                GROUP BY 1
                """)
            : _db.Database.SqlQuery<DayRow>($"""
                SELECT (occurred_at AT TIME ZONE {ColombiaTime.IanaId})::date AS "Day", count(*)::int AS "Count"
                FROM business_events WHERE type = ANY({typeValues}) AND occurred_at >= {fromUtc}
                GROUP BY 1
                """), cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DailyCount>> GetDailyNewBusinessesAsync(DateTime fromUtc, CancellationToken cancellationToken = default) =>
        Daily(_db.Database.SqlQuery<DayRow>($"""
            SELECT (created_at AT TIME ZONE {ColombiaTime.IanaId})::date AS "Day", count(*)::int AS "Count"
            FROM businesses WHERE created_at >= {fromUtc} AND NOT is_deleted GROUP BY 1
            """), cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<DailyCount>> GetDailyNewUsersAsync(DateTime fromUtc, CancellationToken cancellationToken = default) =>
        Daily(_db.Database.SqlQuery<DayRow>($"""
            SELECT (created_at AT TIME ZONE {ColombiaTime.IanaId})::date AS "Day", count(*)::int AS "Count"
            FROM users WHERE created_at >= {fromUtc} GROUP BY 1
            """), cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<DailyCount>> GetDailyNewReviewsAsync(DateTime fromUtc, CancellationToken cancellationToken = default) =>
        Daily(_db.Database.SqlQuery<DayRow>($"""
            SELECT (created_at AT TIME ZONE {ColombiaTime.IanaId})::date AS "Day", count(*)::int AS "Count"
            FROM reviews WHERE created_at >= {fromUtc} GROUP BY 1
            """), cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TopBusinessRow>> GetTopViewedAsync(DateTime fromUtc, int take, CancellationToken cancellationToken = default) =>
        await _db.BusinessEvents.AsNoTracking()
            .Where(e => e.Type == BusinessEventType.View && e.OccurredAt >= fromUtc)
            .GroupBy(e => e.BusinessId)
            .Select(g => new { BusinessId = g.Key, Views = g.Count() })
            .OrderByDescending(g => g.Views).Take(take)
            .Join(_db.Businesses, g => g.BusinessId, b => b.Id, (g, b) => new TopBusinessRow(b.Id, b.Name, b.Slug, g.Views))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task<int> DeleteOlderThanAsync(DateTime utc, CancellationToken cancellationToken = default) =>
        _db.BusinessEvents.Where(e => e.OccurredAt < utc).ExecuteDeleteAsync(cancellationToken);

    private static async Task<IReadOnlyList<DailyCount>> Daily(IQueryable<DayRow> query, CancellationToken cancellationToken) =>
        (await query.ToListAsync(cancellationToken).ConfigureAwait(false)).Select(r => new DailyCount(r.Day, r.Count)).ToList();

    /// <summary>Fila con el total de un día.</summary>
    public sealed class DayRow
    {
        /// <summary>Día.</summary>
        public DateOnly Day { get; set; }

        /// <summary>Cantidad.</summary>
        public int Count { get; set; }
    }
}

/// <summary>Implementación de <see cref="ISeoRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class SeoRepository(AppDbContext db) : ISeoRepository
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <inheritdoc />
    public Task<int> CountPublishedAsync(CancellationToken cancellationToken = default) =>
        _db.Businesses.CountAsync(b => b.Status == BusinessStatus.Published, cancellationToken);

    /// <summary>Rutas públicas (negocios y lugares de interés) para el sitemap.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    public async Task<IReadOnlyList<SitemapBusiness>> GetBusinessPageAsync(int page, int pageSize, DateTime utcNow, CancellationToken cancellationToken = default) =>
        (await _db.Businesses.AsNoTracking().Where(b => b.Status == BusinessStatus.Published).OrderBy(b => b.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(b => new
            {
                b.Slug, b.Kind, b.UpdatedAt,
                Promoted = b.Kind == ListingKind.Place || _db.BusinessSubscriptions.Any(s => s.BusinessId == b.Id && s.Status == EntitlementStatus.Active
                    && s.StartsAt <= utcNow && s.EndsAt > utcNow && s.Plan.SearchEngineVisibility)
            }).ToListAsync(cancellationToken).ConfigureAwait(false))
        .Select(b => new SitemapBusiness(Business.PublicPath(b.Kind, b.Slug), b.UpdatedAt, b.Promoted)).ToList();

    /// <inheritdoc />
    public async Task<IReadOnlyList<LocationWithBusinesses>> GetLocationsAsync(CancellationToken cancellationToken = default)
    {
        var municipalities = await _db.Businesses.AsNoTracking().Where(b => b.Status == BusinessStatus.Published)
            .GroupBy(b => new { DepartmentSlug = b.Municipality.Department.Slug, MunicipalitySlug = b.Municipality.Slug })
            .Select(g => new { g.Key.DepartmentSlug, g.Key.MunicipalitySlug, LastModified = g.Max(b => b.UpdatedAt) })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var departments = municipalities.GroupBy(m => m.DepartmentSlug)
            .Select(g => new LocationWithBusinesses(g.Key, null, g.Max(x => x.LastModified)));
        return departments.Concat(municipalities.Select(m => new LocationWithBusinesses(m.DepartmentSlug, m.MunicipalitySlug, m.LastModified)))
            .OrderBy(l => l.DepartmentSlug).ThenBy(l => l.MunicipalitySlug).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<(string Slug, DateTime LastModified)>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        (await _db.Businesses.AsNoTracking().Where(b => b.Status == BusinessStatus.Published && b.PrimaryCategory.IsActive)
            .GroupBy(b => b.PrimaryCategory.Slug).Select(g => new { Slug = g.Key, LastModified = g.Max(b => b.UpdatedAt) })
            .ToListAsync(cancellationToken).ConfigureAwait(false))
        .Select(c => (c.Slug, c.LastModified)).ToList();

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoryLocationWithBusinesses>> GetCategoryLocationsAsync(CancellationToken cancellationToken = default) =>
        await _db.Businesses.AsNoTracking().Where(b => b.Status == BusinessStatus.Published && b.PrimaryCategory.IsActive)
            .GroupBy(b => new { DepartmentSlug = b.Municipality.Department.Slug, MunicipalitySlug = b.Municipality.Slug, CategorySlug = b.PrimaryCategory.Slug })
            .Select(g => new CategoryLocationWithBusinesses(g.Key.DepartmentSlug, g.Key.MunicipalitySlug, g.Key.CategorySlug, g.Max(b => b.UpdatedAt)))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
}

/// <summary>Implementación de <see cref="IDashboardRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class DashboardRepository(AppDbContext db) : IDashboardRepository
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <inheritdoc />
    public async Task<DashboardDto> GetAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var byStatus = await _db.Businesses.AsNoTracking().GroupBy(b => b.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var from30 = utcNow.AddDays(-30);
        return new DashboardDto(
            await _db.Users.CountAsync(u => u.Status != UserStatus.Deleted, cancellationToken).ConfigureAwait(false),
            await _db.Users.CountAsync(u => u.CreatedAt >= utcNow.AddDays(-7), cancellationToken).ConfigureAwait(false),
            Enum.GetValues<BusinessStatus>().ToDictionary(s => s, s => byStatus.FirstOrDefault(x => x.Key == s)?.Count ?? 0),
            await _db.Businesses.CountAsync(b => b.IsVerified, cancellationToken).ConfigureAwait(false),
            await _db.Reviews.CountAsync(cancellationToken).ConfigureAwait(false),
            await _db.Reports.CountAsync(r => r.Status == ReportStatus.Open, cancellationToken).ConfigureAwait(false),
            await _db.OwnershipClaims.CountAsync(c => c.Status == ClaimStatus.Pending, cancellationToken).ConfigureAwait(false),
            await _db.BillingOrders.CountAsync(o => o.Status == OrderStatus.Pending, cancellationToken).ConfigureAwait(false),
            await _db.BillingOrders.Where(o => o.Status == OrderStatus.Paid && o.PaidAt >= from30).SumAsync(o => (long?)o.AmountCop, cancellationToken).ConfigureAwait(false) ?? 0,
            await _db.BusinessSubscriptions.CountAsync(s => s.Status == EntitlementStatus.Active && s.StartsAt <= utcNow && s.EndsAt > utcNow, cancellationToken).ConfigureAwait(false),
            await _db.FeaturedListings.CountAsync(f => f.Status == EntitlementStatus.Active && f.StartsAt <= utcNow && f.EndsAt > utcNow, cancellationToken).ConfigureAwait(false),
            await _db.AdCampaigns.CountAsync(a => a.Status == AdStatus.Active && a.StartsAt <= utcNow && a.EndsAt > utcNow, cancellationToken).ConfigureAwait(false));
    }
}
