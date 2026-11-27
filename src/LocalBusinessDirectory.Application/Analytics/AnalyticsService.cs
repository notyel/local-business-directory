using System.Security.Cryptography;
using System.Text;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Operations;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Analytics;

public sealed record DailyCount(DateOnly Date, int Count);

public sealed record TopBusinessRow(Guid BusinessId, string Name, string Slug, int Views);

public sealed record BusinessStatsDto(
    Guid BusinessId, string BusinessName, string Slug, int Days, bool AdvancedEnabled, string PlanName,
    IReadOnlyDictionary<BusinessEventType, int> Totals, IReadOnlyList<DailyCount> DailyViews, IReadOnlyList<DailyCount> DailyContacts);

public sealed record GlobalStatsDto(int Days, IReadOnlyList<DailyCount> DailyViews, IReadOnlyList<DailyCount> NewBusinesses, IReadOnlyList<DailyCount> NewUsers, IReadOnlyList<DailyCount> NewReviews, IReadOnlyList<TopBusinessRow> TopBusinesses);

public sealed class AnalyticsOptions
{
    public const string SectionName = "Analytics";

    /// <summary>Clave HMAC para anonimizar el identificador de visitante (configurar en secretos).</summary>
    public string VisitorHashKey { get; set; } = string.Empty;

    public int RetentionMonths { get; set; } = 13;
}

public interface IAnalyticsRepository
{
    void Add(BusinessEvent businessEvent);
    void AddRange(IEnumerable<BusinessEvent> events);
    Task<bool> ExistsSinceAsync(Guid businessId, BusinessEventType type, string visitorHash, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<BusinessEventType, int>> GetTotalsAsync(Guid businessId, DateTime fromUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyCount>> GetDailyAsync(Guid? businessId, IReadOnlyCollection<BusinessEventType> types, DateTime fromUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyCount>> GetDailyNewBusinessesAsync(DateTime fromUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyCount>> GetDailyNewUsersAsync(DateTime fromUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyCount>> GetDailyNewReviewsAsync(DateTime fromUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TopBusinessRow>> GetTopViewedAsync(DateTime fromUtc, int take, CancellationToken cancellationToken = default);
    Task<int> DeleteOlderThanAsync(DateTime utc, CancellationToken cancellationToken = default);
}

public interface IAnalyticsService
{
    Task<bool> RecordAsync(Guid businessId, BusinessEventType type, string visitorId, Guid? userId, CancellationToken cancellationToken = default);
    Task RecordImpressionsAsync(IReadOnlyCollection<Guid> businessIds, string visitorId, Guid? userId, CancellationToken cancellationToken = default);
    Task<Result<BusinessStatsDto>> GetBusinessStatsAsync(Actor actor, Guid businessId, int days, CancellationToken cancellationToken = default);
    Task<GlobalStatsDto> GetGlobalStatsAsync(int days, CancellationToken cancellationToken = default);
}

public sealed class AnalyticsService(
    IAnalyticsRepository events,
    IBusinessRepository businesses,
    IPlanLimitService planLimits,
    IUnitOfWork unitOfWork,
    IClock clock,
    IOptions<AnalyticsOptions> options) : IAnalyticsService
{
    public static readonly TimeSpan ViewDeduplicationWindow = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan ClickDeduplicationWindow = TimeSpan.FromMinutes(1);
    public static readonly int[] AllowedDays = [7, 30, 90];

    private static readonly BusinessEventType[] ContactTypes =
        [BusinessEventType.PhoneClick, BusinessEventType.WhatsAppClick, BusinessEventType.WebsiteClick, BusinessEventType.EmailClick, BusinessEventType.DirectionsClick];

    public async Task<bool> RecordAsync(Guid businessId, BusinessEventType type, string visitorId, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(type) || type == BusinessEventType.SearchImpression || string.IsNullOrWhiteSpace(visitorId))
        {
            return false;
        }

        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || business.Status != BusinessStatus.Published || (userId is not null && business.OwnerId == userId))
        {
            return false;
        }

        var now = clock.UtcNow;
        var hash = HashVisitor(visitorId);
        var window = type == BusinessEventType.View ? ViewDeduplicationWindow : ClickDeduplicationWindow;
        if (await events.ExistsSinceAsync(businessId, type, hash, now - window, cancellationToken))
        {
            return false;
        }

        events.Add(new BusinessEvent { BusinessId = businessId, Type = type, VisitorHash = hash, UserId = userId, OccurredAt = now });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task RecordImpressionsAsync(IReadOnlyCollection<Guid> businessIds, string visitorId, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (businessIds.Count == 0 || string.IsNullOrWhiteSpace(visitorId))
        {
            return;
        }

        var now = clock.UtcNow;
        var hash = HashVisitor(visitorId);
        events.AddRange(businessIds.Distinct().Select(id => new BusinessEvent
        {
            BusinessId = id,
            Type = BusinessEventType.SearchImpression,
            VisitorHash = hash,
            UserId = userId,
            OccurredAt = now
        }));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result<BusinessStatsDto>> GetBusinessStatsAsync(Actor actor, Guid businessId, int days, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<BusinessStatsDto>.NotFound();
        }

        var limits = await planLimits.GetForBusinessAsync(businessId, cancellationToken);
        var advanced = limits.IncludesAnalytics || actor.IsAdmin;
        days = AllowedDays.Contains(days) ? days : 30;
        if (!advanced)
        {
            days = 30;
        }

        var from = StartOfColombiaDayUtc(days);
        var totals = await events.GetTotalsAsync(businessId, from, cancellationToken);
        IReadOnlyList<DailyCount> views = [];
        IReadOnlyList<DailyCount> contacts = [];
        if (advanced)
        {
            views = Fill(await events.GetDailyAsync(businessId, [BusinessEventType.View], from, cancellationToken), days);
            contacts = Fill(await events.GetDailyAsync(businessId, ContactTypes, from, cancellationToken), days);
        }

        return Result.Success(new BusinessStatsDto(business.Id, business.Name, business.Slug, days, advanced, limits.PlanName, totals, views, contacts));
    }

    public async Task<GlobalStatsDto> GetGlobalStatsAsync(int days, CancellationToken cancellationToken = default)
    {
        days = AllowedDays.Contains(days) ? days : 30;
        var from = StartOfColombiaDayUtc(days);
        return new GlobalStatsDto(
            days,
            Fill(await events.GetDailyAsync(null, [BusinessEventType.View], from, cancellationToken), days),
            Fill(await events.GetDailyNewBusinessesAsync(from, cancellationToken), days),
            Fill(await events.GetDailyNewUsersAsync(from, cancellationToken), days),
            Fill(await events.GetDailyNewReviewsAsync(from, cancellationToken), days),
            await events.GetTopViewedAsync(from, 10, cancellationToken));
    }

    public string HashVisitor(string visitorId)
    {
        var key = options.Value.VisitorHashKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException("Configure Analytics:VisitorHashKey.");
        }

        return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(visitorId)))[..32];
    }

    private DateTime StartOfColombiaDayUtc(int days)
    {
        var localToday = DateOnly.FromDateTime(clock.ColombiaNow()).AddDays(-(days - 1));
        return TimeZoneInfo.ConvertTimeToUtc(localToday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), OpeningHours.ColombiaTimeZone);
    }

    private IReadOnlyList<DailyCount> Fill(IReadOnlyList<DailyCount> data, int days)
    {
        var today = DateOnly.FromDateTime(clock.ColombiaNow());
        var map = data.ToDictionary(d => d.Date, d => d.Count);
        return Enumerable.Range(0, days).Select(i => today.AddDays(-(days - 1 - i)))
            .Select(d => new DailyCount(d, map.GetValueOrDefault(d))).ToList();
    }
}
