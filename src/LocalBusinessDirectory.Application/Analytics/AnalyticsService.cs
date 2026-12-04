using LocalBusinessDirectory.Application.Common.Validation;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Operations;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Analytics;

/// <summary>Total de un día.</summary>
/// <param name="Date">Fecha.</param>
/// <param name="Count">Cantidad.</param>
public sealed record DailyCount(DateOnly Date, int Count);

/// <summary>Negocio entre los más vistos.</summary>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Views">Visitas.</param>
public sealed record TopBusinessRow(Guid BusinessId, string Name, string Slug, int Views);

/// <summary>Estadísticas de un negocio.</summary>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Days">Días.</param>
/// <param name="AdvancedEnabled">Si el plan incluye estadísticas avanzadas.</param>
/// <param name="PlanName">Nombre del plan.</param>
/// <param name="Totals">Totales.</param>
/// <param name="DailyViews">Visitas por día.</param>
/// <param name="DailyContacts">Contactos por día.</param>
public sealed record BusinessStatsDto(
    Guid BusinessId, string BusinessName, string Slug, int Days, bool AdvancedEnabled, string PlanName,
    IReadOnlyDictionary<BusinessEventType, int> Totals, IReadOnlyList<DailyCount> DailyViews, IReadOnlyList<DailyCount> DailyContacts);

/// <summary>Estadísticas de todo el sitio.</summary>
/// <param name="Days">Días.</param>
/// <param name="DailyViews">Visitas por día.</param>
/// <param name="NewBusinesses">Negocios nuevos.</param>
/// <param name="NewUsers">Usuarios nuevos.</param>
/// <param name="NewReviews">Reseñas nuevas.</param>
/// <param name="TopBusinesses">Negocios más vistos.</param>
public sealed record GlobalStatsDto(int Days, IReadOnlyList<DailyCount> DailyViews, IReadOnlyList<DailyCount> NewBusinesses, IReadOnlyList<DailyCount> NewUsers, IReadOnlyList<DailyCount> NewReviews, IReadOnlyList<TopBusinessRow> TopBusinesses);

/// <summary>Configuración de las estadísticas.</summary>
public sealed class AnalyticsOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Analytics";

    /// <summary>Clave HMAC para anonimizar el identificador de visitante (configurar en secretos).</summary>
    [NotEmptyOrWhitespace]
    public string VisitorHashKey { get; set; } = string.Empty;

    /// <summary>Meses que se conservan los eventos.</summary>
    [Range(1, 120)]
    public int RetentionMonths { get; set; } = 13;
}

/// <summary>Persistencia de eventos de estadísticas.</summary>
public interface IAnalyticsRepository
{
    /// <summary>Agrega un evento.</summary>
    /// <param name="businessEvent">Evento.</param>
    void Add(BusinessEvent businessEvent);

    /// <summary>Agrega varios eventos.</summary>
    /// <param name="events">Eventos.</param>
    void AddRange(IEnumerable<BusinessEvent> events);

    /// <summary>Indica si ya hay un evento igual reciente.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="type">Tipo.</param>
    /// <param name="visitorHash">Huella del visitante.</param>
    /// <param name="sinceUtc">Fecha inicial (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> ExistsSinceAsync(Guid businessId, BusinessEventType type, string visitorHash, DateTime sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>Totales por tipo de evento.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="fromUtc">Inicio del periodo (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyDictionary<BusinessEventType, int>> GetTotalsAsync(Guid businessId, DateTime fromUtc, CancellationToken cancellationToken = default);

    /// <summary>Totales diarios de eventos.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="types">Tipos.</param>
    /// <param name="fromUtc">Inicio del periodo (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<DailyCount>> GetDailyAsync(Guid? businessId, IReadOnlyCollection<BusinessEventType> types, DateTime fromUtc, CancellationToken cancellationToken = default);

    /// <summary>Negocios nuevos por día.</summary>
    /// <param name="fromUtc">Inicio del periodo (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<DailyCount>> GetDailyNewBusinessesAsync(DateTime fromUtc, CancellationToken cancellationToken = default);

    /// <summary>Usuarios nuevos por día.</summary>
    /// <param name="fromUtc">Inicio del periodo (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<DailyCount>> GetDailyNewUsersAsync(DateTime fromUtc, CancellationToken cancellationToken = default);

    /// <summary>Reseñas nuevas por día.</summary>
    /// <param name="fromUtc">Inicio del periodo (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<DailyCount>> GetDailyNewReviewsAsync(DateTime fromUtc, CancellationToken cancellationToken = default);

    /// <summary>Negocios más vistos.</summary>
    /// <param name="fromUtc">Inicio del periodo (UTC).</param>
    /// <param name="take">Máximo de elementos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<TopBusinessRow>> GetTopViewedAsync(DateTime fromUtc, int take, CancellationToken cancellationToken = default);

    /// <summary>Elimina los eventos antiguos.</summary>
    /// <param name="utc">Fecha en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> DeleteOlderThanAsync(DateTime utc, CancellationToken cancellationToken = default);
}

/// <summary>Registro y consulta de estadísticas.</summary>
public interface IAnalyticsService
{
    /// <summary>Registra un evento.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="type">Tipo.</param>
    /// <param name="visitorId">Identificador del visitante.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> RecordAsync(Guid businessId, BusinessEventType type, string visitorId, Guid? userId, CancellationToken cancellationToken = default);

    /// <summary>Registra apariciones en resultados.</summary>
    /// <param name="businessIds">Identificadores de los negocios.</param>
    /// <param name="visitorId">Identificador del visitante.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task RecordImpressionsAsync(IReadOnlyCollection<Guid> businessIds, string visitorId, Guid? userId, CancellationToken cancellationToken = default);

    /// <summary>Estadísticas de un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="days">Días.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>BusinessStatsDto</c>).</returns>
    Task<Result<BusinessStatsDto>> GetBusinessStatsAsync(Actor actor, Guid businessId, int days, CancellationToken cancellationToken = default);

    /// <summary>Estadísticas de todo el sitio.</summary>
    /// <param name="days">Días.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="GlobalStatsDto"/>).</returns>
    Task<GlobalStatsDto> GetGlobalStatsAsync(int days, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IAnalyticsService"/>.</summary>
/// <param name="events">Dependencia <see cref="IAnalyticsRepository"/>.</param>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="planLimits">Dependencia <see cref="IPlanLimitService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="options">Opciones.</param>
public sealed class AnalyticsService(
    IAnalyticsRepository events,
    IBusinessRepository businesses,
    IPlanLimitService planLimits,
    IUnitOfWork unitOfWork,
    IClock clock,
    IOptions<AnalyticsOptions> options) : IAnalyticsService
{
    private readonly IAnalyticsRepository _events = events ?? throw new ArgumentNullException(nameof(events));
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IPlanLimitService _planLimits = planLimits ?? throw new ArgumentNullException(nameof(planLimits));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly IOptions<AnalyticsOptions> _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <summary>Tiempo en que no se repite el conteo de una visita.</summary>
    public static readonly TimeSpan ViewDeduplicationWindow = TimeSpan.FromMinutes(30);

    /// <summary>Tiempo en que no se repite el conteo de un clic.</summary>
    public static readonly TimeSpan ClickDeduplicationWindow = TimeSpan.FromMinutes(1);

    /// <summary>Periodos permitidos, en días.</summary>
    public static readonly int[] AllowedDays = [7, 30, 90];

    private static readonly BusinessEventType[] ContactTypes =
        [BusinessEventType.PhoneClick, BusinessEventType.WhatsAppClick, BusinessEventType.WebsiteClick, BusinessEventType.EmailClick, BusinessEventType.DirectionsClick];

    /// <inheritdoc />
    public async Task<bool> RecordAsync(Guid businessId, BusinessEventType type, string visitorId, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(type) || type == BusinessEventType.SearchImpression || string.IsNullOrWhiteSpace(visitorId))
        {
            return false;
        }

        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || business.Status != BusinessStatus.Published || (userId is not null && business.OwnerId == userId))
        {
            return false;
        }

        var now = _clock.UtcNow;
        var hash = HashVisitor(visitorId);
        var window = type == BusinessEventType.View ? ViewDeduplicationWindow : ClickDeduplicationWindow;
        if (await _events.ExistsSinceAsync(businessId, type, hash, now - window, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        _events.Add(new BusinessEvent { BusinessId = businessId, Type = type, VisitorHash = hash, UserId = userId, OccurredAt = now });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public async Task RecordImpressionsAsync(IReadOnlyCollection<Guid> businessIds, string visitorId, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (businessIds.Count == 0 || string.IsNullOrWhiteSpace(visitorId))
        {
            return;
        }

        var now = _clock.UtcNow;
        var hash = HashVisitor(visitorId);
        _events.AddRange(businessIds.Distinct().Select(id => new BusinessEvent
        {
            BusinessId = id,
            Type = BusinessEventType.SearchImpression,
            VisitorHash = hash,
            UserId = userId,
            OccurredAt = now
        }));
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Result<BusinessStatsDto>> GetBusinessStatsAsync(Actor actor, Guid businessId, int days, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<BusinessStatsDto>.NotFound();
        }

        var limits = await _planLimits.GetForBusinessAsync(businessId, cancellationToken).ConfigureAwait(false);
        var advanced = limits.IncludesAnalytics || actor.IsAdmin;
        days = AllowedDays.Contains(days) ? days : 30;
        if (!advanced)
        {
            days = 30;
        }

        var from = StartOfColombiaDayUtc(days);
        var totals = await _events.GetTotalsAsync(businessId, from, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<DailyCount> views = [];
        IReadOnlyList<DailyCount> contacts = [];
        if (advanced)
        {
            views = Fill(await _events.GetDailyAsync(businessId, [BusinessEventType.View], from, cancellationToken).ConfigureAwait(false), days);
            contacts = Fill(await _events.GetDailyAsync(businessId, ContactTypes, from, cancellationToken).ConfigureAwait(false), days);
        }

        return Result.Success(new BusinessStatsDto(business.Id, business.Name, business.Slug, days, advanced, limits.PlanName, totals, views, contacts));
    }

    /// <inheritdoc />
    public async Task<GlobalStatsDto> GetGlobalStatsAsync(int days, CancellationToken cancellationToken = default)
    {
        days = AllowedDays.Contains(days) ? days : 30;
        var from = StartOfColombiaDayUtc(days);
        return new GlobalStatsDto(
            days,
            Fill(await _events.GetDailyAsync(null, [BusinessEventType.View], from, cancellationToken).ConfigureAwait(false), days),
            Fill(await _events.GetDailyNewBusinessesAsync(from, cancellationToken).ConfigureAwait(false), days),
            Fill(await _events.GetDailyNewUsersAsync(from, cancellationToken).ConfigureAwait(false), days),
            Fill(await _events.GetDailyNewReviewsAsync(from, cancellationToken).ConfigureAwait(false), days),
            await _events.GetTopViewedAsync(from, 10, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>Calcula la huella anónima del visitante.</summary>
    /// <param name="visitorId">Identificador del visitante.</param>
    /// <returns>El texto resultante.</returns>
    public string HashVisitor(string visitorId)
    {
        var key = _options.Value.VisitorHashKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(ErrorMessages.ConfigureAnalyticsVisitorHashKey);
        }

        return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(visitorId)))[..32];
    }

    private DateTime StartOfColombiaDayUtc(int days)
    {
        var localToday = DateOnly.FromDateTime(_clock.ColombiaNow()).AddDays(-(days - 1));
        return TimeZoneInfo.ConvertTimeToUtc(localToday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), OpeningHours.ColombiaTimeZone);
    }

    private IReadOnlyList<DailyCount> Fill(IReadOnlyList<DailyCount> data, int days)
    {
        var today = DateOnly.FromDateTime(_clock.ColombiaNow());
        var map = data.ToDictionary(d => d.Date, d => d.Count);
        return Enumerable.Range(0, days).Select(i => today.AddDays(-(days - 1 - i)))
            .Select(d => new DailyCount(d, map.GetValueOrDefault(d))).ToList();
    }
}
