using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Businesses;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Administration;

public sealed record DashboardDto(
    int TotalUsers, int NewUsers7Days, IReadOnlyDictionary<BusinessStatus, int> BusinessesByStatus, int VerifiedBusinesses,
    int TotalReviews, int OpenReports, int PendingClaims, int PendingOrders, long PaidRevenue30DaysCop, int ActiveSubscriptions, int ActiveFeatured, int ActiveAds);

public interface IDashboardRepository
{
    Task<DashboardDto> GetAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}

public interface IAdminDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default);
}

public sealed class AdminDashboardService(IDashboardRepository repository, IClock clock) : IAdminDashboardService
{
    public Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default) => repository.GetAsync(clock.UtcNow, cancellationToken);
}

public sealed record MaintenanceReport(int ExpiredSubscriptions, int ExpiredFeatured, int EndedAds, int ExpiryNotices, int DeletedSessions, int DeletedTokens, int DeletedEvents);

public interface IMaintenanceService
{
    Task<MaintenanceReport> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>Tareas diarias: vencimientos de monetización, avisos y limpieza de datos caducados.</summary>
public sealed class MaintenanceService(
    IBillingRepository billing,
    IAdRepository ads,
    ISessionRepository sessions,
    ITokenRepository tokens,
    IAnalyticsRepository analytics,
    IUserRepository users,
    IEmailQueue emailQueue,
    IAppUrls urls,
    IUnitOfWork unitOfWork,
    IClock clock,
    IMemoryCache cache,
    IOptions<AnalyticsOptions> analyticsOptions,
    ILogger<MaintenanceService> logger) : IMaintenanceService
{
    public static readonly TimeSpan ExpiryNoticeWindow = TimeSpan.FromDays(7);

    public async Task<MaintenanceReport> RunAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var expiredSubscriptions = await billing.ExpireSubscriptionsAsync(now, cancellationToken);
        var expiredFeatured = await billing.ExpireFeaturedAsync(now, cancellationToken);
        var endedAds = await ads.EndExpiredAsync(now, cancellationToken);
        if (expiredFeatured > 0)
        {
            BillingService.InvalidateFeaturedCache(cache);
        }

        var notices = 0;
        foreach (var subscription in await billing.ListExpiringUnnotifiedAsync(now, now + ExpiryNoticeWindow, cancellationToken))
        {
            if (subscription.EndsAt is not { } endsAt)
            {
                continue;
            }

            subscription.ExpiryNotifiedAt = now;
            if (subscription.Business.OwnerId is not { } ownerId)
            {
                continue;
            }

            var owner = await users.FindByIdAsync(ownerId, cancellationToken);
            if (owner is null || owner.Status != Domain.Identity.UserStatus.Active)
            {
                continue;
            }

            emailQueue.Enqueue(owner.Email, EmailTemplates.SubscriptionExpiring(
                owner.DisplayName, subscription.Business.Name, subscription.Plan.Name, OpeningHours.ToColombiaTime(endsAt), urls.ManageBusiness(subscription.BusinessId)));
            notices++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var deletedSessions = await sessions.DeleteExpiredAsync(now.AddDays(-30), cancellationToken);
        var deletedTokens = await tokens.DeleteStaleAsync(now.AddDays(-7), cancellationToken);
        var deletedEvents = await analytics.DeleteOlderThanAsync(now.AddMonths(-analyticsOptions.Value.RetentionMonths), cancellationToken);

        var report = new MaintenanceReport(expiredSubscriptions, expiredFeatured, endedAds, notices, deletedSessions, deletedTokens, deletedEvents);
        logger.LogInformation("Mantenimiento ejecutado: {@Report}", report);
        return report;
    }
}
