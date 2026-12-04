using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Administration;

/// <summary>Indicadores del panel de administración.</summary>
/// <param name="TotalUsers">Total de usuarios.</param>
/// <param name="NewUsers7Days">Usuarios nuevos en 7 días.</param>
/// <param name="BusinessesByStatus">Negocios por estado.</param>
/// <param name="VerifiedBusinesses">Negocios verificados.</param>
/// <param name="TotalReviews">Total de reseñas.</param>
/// <param name="OpenReports">Reportes abiertos.</param>
/// <param name="PendingClaims">Reclamaciones pendientes.</param>
/// <param name="PendingOrders">Órdenes pendientes.</param>
/// <param name="PaidRevenue30DaysCop">Ingresos de 30 días en pesos colombianos.</param>
/// <param name="ActiveSubscriptions">Suscripciones activas.</param>
/// <param name="ActiveFeatured">Destacados activos.</param>
/// <param name="ActiveAds">Campañas activas.</param>
public sealed record DashboardDto(
    int TotalUsers, int NewUsers7Days, IReadOnlyDictionary<BusinessStatus, int> BusinessesByStatus, int VerifiedBusinesses,
    int TotalReviews, int OpenReports, int PendingClaims, int PendingOrders, long PaidRevenue30DaysCop, int ActiveSubscriptions, int ActiveFeatured, int ActiveAds);

/// <summary>Consultas del panel de administración.</summary>
public interface IDashboardRepository
{
    /// <summary>Obtiene los indicadores.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="DashboardDto"/>).</returns>
    Task<DashboardDto> GetAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}

/// <summary>Indicadores del panel de administración.</summary>
public interface IAdminDashboardService
{
    /// <summary>Obtiene los indicadores.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="DashboardDto"/>).</returns>
    Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IAdminDashboardService"/>.</summary>
/// <param name="repository">Dependencia <see cref="IDashboardRepository"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class AdminDashboardService(IDashboardRepository repository, IClock clock) : IAdminDashboardService
{
    private readonly IDashboardRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default) => _repository.GetAsync(_clock.UtcNow, cancellationToken);
}

/// <summary>Resultado de una pasada de mantenimiento.</summary>
/// <param name="ExpiredSubscriptions">Suscripciones vencidas.</param>
/// <param name="ExpiredFeatured">Destacados vencidos.</param>
/// <param name="EndedAds">Campañas finalizadas.</param>
/// <param name="ExpiryNotices">Avisos de vencimiento enviados.</param>
/// <param name="DeletedSessions">Sesiones eliminadas.</param>
/// <param name="DeletedTokens">Tokens eliminados.</param>
/// <param name="DeletedEvents">Eventos eliminados.</param>
public sealed record MaintenanceReport(int ExpiredSubscriptions, int ExpiredFeatured, int EndedAds, int ExpiryNotices, int DeletedSessions, int DeletedTokens, int DeletedEvents);

/// <summary>Mantenimiento periódico de los datos.</summary>
public interface IMaintenanceService
{
    /// <summary>Ejecuta una pasada de mantenimiento.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="MaintenanceReport"/>).</returns>
    Task<MaintenanceReport> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>Tareas diarias: vencimientos de monetización, avisos y limpieza de datos caducados.</summary>
/// <param name="billing">Dependencia <see cref="IBillingRepository"/>.</param>
/// <param name="ads">Dependencia <see cref="IAdRepository"/>.</param>
/// <param name="sessions">Dependencia <see cref="ISessionRepository"/>.</param>
/// <param name="tokens">Dependencia <see cref="ITokenRepository"/>.</param>
/// <param name="analytics">Dependencia <see cref="IAnalyticsRepository"/>.</param>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="emailQueue">Dependencia <see cref="IEmailQueue"/>.</param>
/// <param name="urls">Dependencia <see cref="IAppUrls"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="cache">Dependencia <see cref="IMemoryCache"/>.</param>
/// <param name="analyticsOptions">Opciones <see cref="AnalyticsOptions"/>.</param>
/// <param name="logger">Registro de eventos.</param>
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
    private readonly IBillingRepository _billing = billing ?? throw new ArgumentNullException(nameof(billing));
    private readonly IAdRepository _ads = ads ?? throw new ArgumentNullException(nameof(ads));
    private readonly ISessionRepository _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
    private readonly ITokenRepository _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
    private readonly IAnalyticsRepository _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly IEmailQueue _emailQueue = emailQueue ?? throw new ArgumentNullException(nameof(emailQueue));
    private readonly IAppUrls _urls = urls ?? throw new ArgumentNullException(nameof(urls));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly IMemoryCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    private readonly IOptions<AnalyticsOptions> _analyticsOptions = analyticsOptions ?? throw new ArgumentNullException(nameof(analyticsOptions));
    private readonly ILogger<MaintenanceService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>Anticipación del aviso de vencimiento.</summary>
    public static readonly TimeSpan ExpiryNoticeWindow = TimeSpan.FromDays(7);

    /// <inheritdoc />
    public async Task<MaintenanceReport> RunAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var expiredSubscriptions = await _billing.ExpireSubscriptionsAsync(now, cancellationToken).ConfigureAwait(false);
        var expiredFeatured = await _billing.ExpireFeaturedAsync(now, cancellationToken).ConfigureAwait(false);
        var endedAds = await _ads.EndExpiredAsync(now, cancellationToken).ConfigureAwait(false);
        if (expiredFeatured > 0)
        {
            BillingService.InvalidateFeaturedCache(_cache);
        }

        var notices = 0;
        foreach (var subscription in await _billing.ListExpiringUnnotifiedAsync(now, now + ExpiryNoticeWindow, cancellationToken).ConfigureAwait(false))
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

            var owner = await _users.FindByIdAsync(ownerId, cancellationToken).ConfigureAwait(false);
            if (owner is null || owner.Status != Domain.Identity.UserStatus.Active)
            {
                continue;
            }

            _emailQueue.Enqueue(owner.Email, EmailTemplates.SubscriptionExpiring(
                owner.DisplayName, subscription.Business.Name, subscription.Plan.Name, ColombiaTime.FromUtc(endsAt), _urls.ManageBusiness(subscription.BusinessId)));
            notices++;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var deletedSessions = await _sessions.DeleteExpiredAsync(now.AddDays(-30), cancellationToken).ConfigureAwait(false);
        var deletedTokens = await _tokens.DeleteStaleAsync(now.AddDays(-7), cancellationToken).ConfigureAwait(false);
        var deletedEvents = await _analytics.DeleteOlderThanAsync(now.AddMonths(-_analyticsOptions.Value.RetentionMonths), cancellationToken).ConfigureAwait(false);

        var report = new MaintenanceReport(expiredSubscriptions, expiredFeatured, endedAds, notices, deletedSessions, deletedTokens, deletedEvents);
        _logger.LogInformation(LogMessages.MantenimientoEjecutado, report);
        return report;
    }
}
