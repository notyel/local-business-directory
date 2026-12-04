using System.Linq.Expressions;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using NpgsqlTypes;

namespace LocalBusinessDirectory.Infrastructure.Repositories;

/// <summary>Implementación de <see cref="IDirectoryRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class DirectoryRepository(AppDbContext db) : IDirectoryRepository
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    private const string TextSearchConfig = "spanish";

    /// <inheritdoc />
    public async Task<PagedResult<BusinessCardData>> SearchAsync(SearchQuery q, CancellationToken cancellationToken = default)
    {
        var point = q.HasGeo ? GeoPoint.Create(q.Latitude!.Value, q.Longitude!.Value) : null;
        var filtered = ApplyFilters(_db.Businesses.AsNoTracking(), q, applyGeo: true, point);
        if (q.ExcludeIds.Count > 0)
        {
            filtered = filtered.Where(b => !q.ExcludeIds.Contains(b.Id));
        }

        var total = await filtered.CountAsync(cancellationToken).ConfigureAwait(false);
        var ordered = ApplySort(filtered, q, point);
        var items = await ToCardsAsync(Project(ordered.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize), point), cancellationToken).ConfigureAwait(false);
        return new PagedResult<BusinessCardData>(items, q.Page, q.PageSize, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BusinessCardData>> GetFeaturedAsync(SearchQuery filters, FeaturedScopeFilter scope, int take, CancellationToken cancellationToken = default)
    {
        var point = filters.HasGeo ? GeoPoint.Create(filters.Latitude!.Value, filters.Longitude!.Value) : null;
        var now = filters.UtcNow;
        var query = ApplyFilters(_db.Businesses.AsNoTracking(), filters, applyGeo: false, point)
            .Where(b => _db.FeaturedListings.Any(f =>
                f.BusinessId == b.Id && f.Status == EntitlementStatus.Active && f.StartsAt <= now && f.EndsAt > now &&
                (f.Scope == FeaturedScope.National ||
                 (scope.DepartmentCode != null && f.Scope == FeaturedScope.Department && f.DepartmentCode == scope.DepartmentCode) ||
                 (scope.MunicipalityCode != null && f.Scope == FeaturedScope.Municipality && f.MunicipalityCode == scope.MunicipalityCode))))
            .OrderBy(b => EF.Functions.Random())
            .Take(take);
        return await ToCardsAsync(Project(query, point), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, ScheduleData>> GetSchedulesAsync(IReadOnlyCollection<Guid> businessIds, DateOnly fromDate, CancellationToken cancellationToken = default)
    {
        if (businessIds.Count == 0)
        {
            return new Dictionary<Guid, ScheduleData>();
        }

        var toDate = fromDate.AddDays(40);
        var hours = await _db.BusinessHours.AsNoTracking().Where(h => businessIds.Contains(h.BusinessId))
            .Select(h => new { h.BusinessId, h.Day, h.OpensAt, h.ClosesAt }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var exceptions = await _db.BusinessHourExceptions.AsNoTracking()
            .Where(e => businessIds.Contains(e.BusinessId) && e.Date >= fromDate && e.Date <= toDate)
            .Select(e => new { e.BusinessId, e.Date, e.IsClosed, e.OpensAt, e.ClosesAt }).ToListAsync(cancellationToken).ConfigureAwait(false);

        var hoursByBusiness = hours.ToLookup(h => h.BusinessId);
        var exceptionsByBusiness = exceptions.ToLookup(e => e.BusinessId);
        return businessIds.Distinct().ToDictionary(id => id, id => new ScheduleData(
            hoursByBusiness[id].Select(h => new HourInterval(h.Day, h.OpensAt, h.ClosesAt)).ToList(),
            exceptionsByBusiness[id].Select(e => new HourExceptionRule(e.Date, e.IsClosed, e.OpensAt, e.ClosesAt)).ToList()));
    }

    /// <inheritdoc />
    public async Task<BusinessDetailData?> GetDetailAsync(string slug, CancellationToken cancellationToken = default)
    {
        var core = await _db.Businesses.AsNoTracking().Where(b => b.Slug == slug)
            .Select(b => new
            {
                b.Id, b.Kind, b.Place, b.OwnerId, b.Name, b.Slug, b.ShortDescription, b.Description, b.Status, b.StatusReason, b.IsVerified,
                PrimaryId = b.PrimaryCategoryId, PrimaryName = b.PrimaryCategory.Name, PrimarySlug = b.PrimaryCategory.Slug,
                b.MunicipalityCode, MunicipalityName = b.Municipality.Name, MunicipalitySlug = b.Municipality.Slug,
                DepartmentCode = b.Municipality.DepartmentCode, DepartmentName = b.Municipality.Department.Name, DepartmentSlug = b.Municipality.Department.Slug,
                b.Address, b.Neighborhood, b.Location,
                b.Phone, b.WhatsApp, b.Email, b.Website, b.FacebookUrl, b.InstagramUrl, b.TikTokUrl, b.XUrl, b.YouTubeUrl,
                b.LogoKey, b.CoverKey, b.RatingAverage, b.ReviewCount, b.FavoriteCount, b.UpdatedAt, b.GalleryLayout
            })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (core is null)
        {
            return null;
        }

        var secondary = await _db.BusinessCategories.AsNoTracking().Where(c => c.BusinessId == core.Id && c.Category.IsActive)
            .Select(c => new DetailCategory(c.CategoryId, c.Category.Name, c.Category.Slug)).ToListAsync(cancellationToken).ConfigureAwait(false);
        var hours = await _db.BusinessHours.AsNoTracking().Where(h => h.BusinessId == core.Id)
            .Select(h => new { h.Day, h.OpensAt, h.ClosesAt }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var exceptions = await _db.BusinessHourExceptions.AsNoTracking().Where(e => e.BusinessId == core.Id)
            .OrderBy(e => e.Date).Select(e => new { e.Date, e.IsClosed, e.OpensAt, e.ClosesAt }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var services = await _db.BusinessServices.AsNoTracking().Where(s => s.BusinessId == core.Id)
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.PriceFrom, s.SortOrder) { CategoryId = s.CategoryId }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var menuCategories = await _db.OfferingCategories.AsNoTracking().Where(c => c.BusinessId == core.Id)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.CreatedAt).Select(c => new { c.Id, c.Name }).ToListAsync(cancellationToken).ConfigureAwait(false);
        // Fotos de productos con su clave de almacenamiento; el servicio las recorta al plan y las convierte en URL.
        var serviceImages = (await _db.OfferingImages.AsNoTracking().Where(i => i.BusinessId == core.Id)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt).Select(i => new { i.Id, i.OfferingId, i.StorageKey }).ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToLookup(i => i.OfferingId);
        services = services.Select(s => s with { Images = serviceImages[s.Id].Select(i => new ServiceImageDto(i.Id, i.StorageKey)).ToList() }).ToList();
        var gallery = await _db.BusinessImages.AsNoTracking().Where(i => i.BusinessId == core.Id && i.Kind == ImageKind.Gallery)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt).Select(i => new { i.StorageKey, i.Caption, i.Credit, i.SourceUrl }).ToListAsync(cancellationToken).ConfigureAwait(false);

        return new BusinessDetailData(
            core.Id, core.OwnerId, core.Name, core.Slug, core.ShortDescription, core.Description, core.Status, core.StatusReason, core.IsVerified,
            new DetailCategory(core.PrimaryId, core.PrimaryName, core.PrimarySlug), secondary,
            core.MunicipalityCode, core.MunicipalityName, core.MunicipalitySlug, core.DepartmentCode, core.DepartmentName, core.DepartmentSlug,
            core.Address, core.Neighborhood, core.Location.Y, core.Location.X,
            core.Phone, core.WhatsApp, core.Email, core.Website, core.FacebookUrl, core.InstagramUrl, core.TikTokUrl, core.XUrl, core.YouTubeUrl,
            core.LogoKey, core.CoverKey, core.RatingAverage, core.ReviewCount, core.FavoriteCount, core.UpdatedAt,
            hours.OrderBy(h => Array.IndexOf(OpeningHours.WeekOrder, h.Day)).ThenBy(h => h.OpensAt).Select(h => new HourInterval(h.Day, h.OpensAt, h.ClosesAt)).ToList(),
            exceptions.Select(e => new HourExceptionRule(e.Date, e.IsClosed, e.OpensAt, e.ClosesAt)).ToList(),
            services,
            gallery.Select(g => new GalleryPhoto(g.StorageKey, g.Caption, g.Credit, g.SourceUrl)).ToList(),
            core.Kind, core.Kind == ListingKind.Place ? core.Place : null)
        {
            GalleryLayout = core.GalleryLayout,
            ServiceCategories = menuCategories.Select(c => (c.Id, c.Name)).ToList()
        };
    }

    /// <inheritdoc />
    public async Task<string?> FindRedirectPathAsync(string oldSlug, CancellationToken cancellationToken = default)
    {
        var target = await _db.BusinessSlugHistory.AsNoTracking().Where(h => h.OldSlug == oldSlug)
            .Join(_db.Businesses, h => h.BusinessId, b => b.Id, (h, b) => new { b.Slug, b.Kind })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        return target is null ? null : Business.PublicPath(target.Kind, target.Slug);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BusinessCardData>> GetNearbyAsync(double latitude, double longitude, Guid excludeId, ListingKind? kind, double radiusMeters, int take, CancellationToken cancellationToken = default)
    {
        var point = GeoPoint.Create(latitude, longitude);
        var query = _db.Businesses.AsNoTracking()
            .Where(b => b.Status == BusinessStatus.Published && b.Id != excludeId && b.Location.IsWithinDistance(point, radiusMeters));
        if (kind is { } k)
        {
            query = query.Where(b => b.Kind == k);
        }

        return await ToCardsAsync(Project(query.OrderBy(b => b.Location.Distance(point)).Take(take), point), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BusinessCardData>> GetCardsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        await ToCardsAsync(Project(_db.Businesses.AsNoTracking().Where(b => ids.Contains(b.Id) && b.Status == BusinessStatus.Published), null), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task<int> CountPublishedAsync(CancellationToken cancellationToken = default) =>
        _db.Businesses.CountAsync(b => b.Status == BusinessStatus.Published, cancellationToken);

    private IQueryable<Business> ApplyFilters(IQueryable<Business> query, SearchQuery q, bool applyGeo, Point? point)
    {
        query = query.Where(b => b.Status == BusinessStatus.Published);

        if (q.Kind is { } kind)
        {
            query = query.Where(b => b.Kind == kind);
        }

        if (!string.IsNullOrWhiteSpace(q.Text))
        {
            var text = q.Text;
            var pattern = QueryableExtensions.LikePattern(TextUtils.NormalizeForComparison(text));
            query = query.Where(b =>
                EF.Property<NpgsqlTsVector>(b, BusinessConfiguration.SearchVectorProperty)
                    .Matches(EF.Functions.WebSearchToTsQuery(TextSearchConfig, PgFunctions.Unaccent(text))) ||
                EF.Functions.ILike(b.NormalizedName, pattern));
        }

        if (q.CategoryIds is { Count: > 0 } categoryIds)
        {
            query = query.Where(b => categoryIds.Contains(b.PrimaryCategoryId) || b.SecondaryCategories.Any(c => categoryIds.Contains(c.CategoryId)));
        }

        if (q.MunicipalityCode is { } municipality)
        {
            query = query.Where(b => b.MunicipalityCode == municipality);
        }
        else if (q.DepartmentCode is { } department)
        {
            // Los códigos DIVIPOLA del municipio empiezan por los 2 dígitos del departamento. Un rango entre
            // departamentos (>= "13" y < "14") usa el índice (status, municipality_code); LIKE '13%' no puede con la
            // intercalación por defecto. Solo hay dígitos, así que el orden es el mismo en cualquier intercalación.
            query = query.Where(b => string.Compare(b.MunicipalityCode, department) >= 0);
            if (int.TryParse(department, out var number) && number < 99)
            {
                var next = (number + 1).ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
                query = query.Where(b => string.Compare(b.MunicipalityCode, next) < 0);
            }
        }

        if (q.VerifiedOnly)
        {
            query = query.Where(b => b.IsVerified);
        }

        if (q.MinRating is { } minRating)
        {
            query = query.Where(b => b.RatingAverage >= minRating && b.ReviewCount > 0);
        }

        if (q.OpenNow)
        {
            query = query.Where(OpenNowPredicate(q.LocalDate, q.LocalTime, q.LocalDay));
        }

        if (applyGeo && point is not null)
        {
            var radius = q.RadiusMeters!.Value;
            query = query.Where(b => b.Location.IsWithinDistance(point, radius));
        }

        return query;
    }

    /// <summary>Misma regla que <see cref="OpeningHours.GetState"/>, traducida a SQL.</summary>
    private Expression<Func<Business, bool>> OpenNowPredicate(DateOnly today, TimeOnly time, DayOfWeek day)
    {
        var yesterday = (DayOfWeek)(((int)day + 6) % 7);
        return b =>
            _db.BusinessHourExceptions.Any(e => e.BusinessId == b.Id && e.Date == today)
                ? _db.BusinessHourExceptions.Any(e => e.BusinessId == b.Id && e.Date == today && !e.IsClosed &&
                                                      e.OpensAt <= time && (e.ClosesAt > time || e.ClosesAt <= e.OpensAt))
                : _db.BusinessHours.Any(h => h.BusinessId == b.Id &&
                                            ((h.Day == day && h.OpensAt <= time && (h.ClosesAt > time || h.ClosesAt <= h.OpensAt)) ||
                                             (h.Day == yesterday && h.ClosesAt <= h.OpensAt && h.ClosesAt > time)));
    }

    private IQueryable<Business> ApplySort(IQueryable<Business> query, SearchQuery q, Point? point)
    {
        var now = q.UtcNow;
        Expression<Func<Business, int>> boost = b => _db.BusinessSubscriptions
            .Where(s => s.BusinessId == b.Id && s.Status == EntitlementStatus.Active && s.StartsAt <= now && s.EndsAt > now)
            .Max(s => (int?)s.Plan.SearchBoost) ?? 0;

        switch (q.Sort)
        {
            case SearchSort.Rating:
                return query.OrderByDescending(b => b.RatingAverage).ThenByDescending(b => b.ReviewCount).ThenBy(b => b.Name);
            case SearchSort.Reviews:
                return query.OrderByDescending(b => b.ReviewCount).ThenByDescending(b => b.RatingAverage).ThenBy(b => b.Name);
            case SearchSort.Newest:
                return query.OrderByDescending(b => b.PublishedAt).ThenBy(b => b.Name);
            case SearchSort.Name:
                return query.OrderBy(b => b.Name);
            case SearchSort.Distance when point is not null:
                return query.OrderBy(b => b.Location.Distance(point)).ThenBy(b => b.Name);
        }

        if (!string.IsNullOrWhiteSpace(q.Text))
        {
            var text = q.Text;
            return query
                .OrderByDescending(b => EF.Property<NpgsqlTsVector>(b, BusinessConfiguration.SearchVectorProperty)
                        .Rank(EF.Functions.WebSearchToTsQuery(TextSearchConfig, PgFunctions.Unaccent(text))) *
                    (1 + 0.25 * (_db.BusinessSubscriptions
                        .Where(s => s.BusinessId == b.Id && s.Status == EntitlementStatus.Active && s.StartsAt <= now && s.EndsAt > now)
                        .Max(s => (int?)s.Plan.SearchBoost) ?? 0)))
                .ThenByDescending(b => b.RatingAverage)
                .ThenBy(b => b.Name);
        }

        return query.OrderByDescending(boost).ThenByDescending(b => b.RatingAverage).ThenByDescending(b => b.ReviewCount).ThenBy(b => b.Name);
    }

    private sealed record CardRow(
        Guid Id, string Slug, string Name, string ShortDescription, string CategoryName, string MunicipalityName, string DepartmentName,
        string Address, Point Location, decimal RatingAverage, int ReviewCount, bool IsVerified, string? LogoKey, string? CoverKey, double? DistanceMeters,
        ListingKind Kind, PlaceType? PlaceType,
        string? Neighborhood, string? Phone, string? WhatsApp, DateTime? PublishedAt,
        string? Admission, string? SuggestedDuration, List<string>? PlaceFeatures);

    private static IQueryable<CardRow> Project(IQueryable<Business> query, Point? point) =>
        query.Select(b => new CardRow(
            b.Id, b.Slug, b.Name, b.ShortDescription, b.PrimaryCategory.Name, b.Municipality.Name, b.Municipality.Department.Name,
            b.Address, b.Location, b.RatingAverage, b.ReviewCount, b.IsVerified, b.LogoKey, b.CoverKey,
            point == null ? null : b.Location.Distance(point),
            b.Kind, b.Kind == ListingKind.Place ? (PlaceType?)b.Place!.Type : null,
            b.Neighborhood, b.Phone, b.WhatsApp, b.PublishedAt,
            b.Kind == ListingKind.Place ? b.Place!.Admission : null,
            b.Kind == ListingKind.Place ? b.Place!.SuggestedDuration : null,
            b.Kind == ListingKind.Place ? b.Place!.Features : null));

    /// <summary>Reseñas de 4 o 5 estrellas aptas para citarse en la tarjeta.</summary>
    private const int MinQuotedRating = 4;

    private const int MaxHighlights = 3;

    private async Task<List<BusinessCardData>> ToCardsAsync(IQueryable<CardRow> rows, CancellationToken cancellationToken)
    {
        var list = await rows.ToListAsync(cancellationToken).ConfigureAwait(false);
        if (list.Count == 0)
        {
            return [];
        }

        // Tres consultas en lote para toda la página: fotos, reseña destacada y servicios.
        var ids = list.Select(r => r.Id).ToList();
        var gallery = (await _db.BusinessImages.AsNoTracking()
                .Where(i => ids.Contains(i.BusinessId) && i.Kind == ImageKind.Gallery)
                .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt)
                .Select(i => new { i.BusinessId, i.StorageKey })
                .ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToLookup(i => i.BusinessId, i => i.StorageKey);

        var reviews = (await _db.Reviews.AsNoTracking()
                .Where(r => ids.Contains(r.BusinessId) && r.Status == ReviewStatus.Published && r.Rating >= MinQuotedRating)
                .GroupBy(r => r.BusinessId)
                .Select(g => g.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt)
                    .Select(r => new { r.BusinessId, r.Comment, r.User.DisplayName, r.Rating, r.CreatedAt })
                    .First())
                .ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToDictionary(r => r.BusinessId, r => new CardReview(r.Comment, r.DisplayName, r.Rating, r.CreatedAt));

        var services = (await _db.BusinessServices.AsNoTracking()
                .Where(s => ids.Contains(s.BusinessId))
                .OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
                .Select(s => new { s.BusinessId, s.Name, s.PriceFrom })
                .ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToLookup(s => s.BusinessId);

        return list.Select(r =>
        {
            var own = services[r.Id].ToList();
            var highlights = r.Kind == ListingKind.Place ? r.PlaceFeatures ?? [] : own.Select(s => s.Name).ToList();
            var extras = new CardExtras(
                r.Neighborhood, r.Phone, r.WhatsApp, r.PublishedAt,
                gallery[r.Id].Where(k => k != r.CoverKey).Take(BusinessCardDto.MaxCardPhotos - 1).ToList(),
                reviews.GetValueOrDefault(r.Id),
                highlights.Take(MaxHighlights).ToList(),
                own.Where(s => s.PriceFrom > 0).Select(s => s.PriceFrom).Min(),
                r.Admission, r.SuggestedDuration);
            return new BusinessCardData(r.Id, r.Slug, r.Name, r.ShortDescription, r.CategoryName, r.MunicipalityName, r.DepartmentName,
                r.Address, r.Location.Y, r.Location.X, r.RatingAverage, r.ReviewCount, r.IsVerified, r.LogoKey, r.CoverKey, r.DistanceMeters,
                r.Kind, r.PlaceType, extras);
        }).ToList();
    }
}
