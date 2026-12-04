using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Monetization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Monetization;

/// <summary>Límites del plan de cada negocio.</summary>
public interface IPlanLimitService
{
    /// <summary>Límites vigentes de un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="PlanLimits"/>).</returns>
    Task<PlanLimits> GetForBusinessAsync(Guid businessId, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IPlanLimitService"/>.</summary>
/// <param name="billing">Dependencia <see cref="IBillingRepository"/>.</param>
/// <param name="plans">Dependencia <see cref="IPlanRepository"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class PlanLimitService(IBillingRepository billing, IPlanRepository plans, IClock clock) : IPlanLimitService
{
    private readonly IBillingRepository _billing = billing ?? throw new ArgumentNullException(nameof(billing));
    private readonly IPlanRepository _plans = plans ?? throw new ArgumentNullException(nameof(plans));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public async Task<PlanLimits> GetForBusinessAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var plan = await _billing.GetCurrentPlanAsync(businessId, now, cancellationToken).ConfigureAwait(false);
        if (plan is not null)
        {
            var endsAt = await _billing.GetCurrentSubscriptionEndAsync(businessId, now, cancellationToken).ConfigureAwait(false);
            return ToLimits(plan, endsAt);
        }

        return ToLimits(await _plans.GetDefaultAsync(cancellationToken).ConfigureAwait(false), null);
    }

    private static PlanLimits ToLimits(SubscriptionPlan plan, DateTime? endsAt) =>
        new(plan.Id, plan.Code, plan.Name, plan.MaxGalleryPhotos, plan.MaxServices, plan.IncludesAnalytics, plan.SearchBoost, endsAt)
        {
            MaxProductImages = plan.MaxProductImages,
            AllowsReviewPhotos = plan.AllowsReviewPhotos,
            GalleryLayouts = plan.GalleryLayouts,
            SearchEngineVisibility = plan.SearchEngineVisibility,
            MaxProductCategories = plan.MaxProductCategories
        };
}

/// <summary>Solicitudes de planes y destacados, y sus pagos.</summary>
public interface IBillingService
{
    /// <summary>Plan y pagos de un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>BusinessBillingDto</c>).</returns>
    Task<Result<BusinessBillingDto>> GetBusinessBillingAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Solicita un plan para un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="planId">Identificador del plan.</param>
    /// <param name="months">Meses.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>string</c>).</returns>
    Task<Result<string>> RequestSubscriptionAsync(Actor actor, Guid businessId, int planId, int months, CancellationToken cancellationToken = default);

    /// <summary>Solicita destacar un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="offerId">Identificador de la oferta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>string</c>).</returns>
    Task<Result<string>> RequestFeaturedAsync(Actor actor, Guid businessId, int offerId, CancellationToken cancellationToken = default);

    /// <summary>Órdenes del usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<OrderRow>> ListMyOrdersAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Busca órdenes.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="kind">Tipo.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<OrderRow>> SearchOrdersAsync(OrderStatus? status, OrderKind? kind, string? query, int page, CancellationToken cancellationToken = default);

    /// <summary>Confirma el pago y activa lo comprado.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="orderId">Identificador de la orden.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ConfirmPaymentAsync(Actor actor, Guid orderId, ConfirmPaymentInput input, CancellationToken cancellationToken = default);

    /// <summary>Anula una orden pendiente.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="orderId">Identificador de la orden.</param>
    /// <param name="reason">Motivo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> CancelOrderAsync(Actor actor, Guid orderId, string? reason, CancellationToken cancellationToken = default);

    /// <summary>Instrucciones de pago.</summary>
    string PaymentInstructions { get; }
}

/// <summary>Implementación de <see cref="IBillingService"/>.</summary>
/// <param name="billing">Dependencia <see cref="IBillingRepository"/>.</param>
/// <param name="plans">Dependencia <see cref="IPlanRepository"/>.</param>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="planLimits">Dependencia <see cref="IPlanLimitService"/>.</param>
/// <param name="emailQueue">Dependencia <see cref="IEmailQueue"/>.</param>
/// <param name="urls">Dependencia <see cref="IAppUrls"/>.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="cache">Dependencia <see cref="IMemoryCache"/>.</param>
/// <param name="options">Opciones.</param>
public sealed class BillingService(
    IBillingRepository billing,
    IPlanRepository plans,
    IBusinessRepository businesses,
    IUserRepository users,
    IPlanLimitService planLimits,
    IEmailQueue emailQueue,
    IAppUrls urls,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IClock clock,
    IMemoryCache cache,
    IOptions<BillingOptions> options) : IBillingService
{
    private readonly IBillingRepository _billing = billing ?? throw new ArgumentNullException(nameof(billing));
    private readonly IPlanRepository _plans = plans ?? throw new ArgumentNullException(nameof(plans));
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly IPlanLimitService _planLimits = planLimits ?? throw new ArgumentNullException(nameof(planLimits));
    private readonly IEmailQueue _emailQueue = emailQueue ?? throw new ArgumentNullException(nameof(emailQueue));
    private readonly IAppUrls _urls = urls ?? throw new ArgumentNullException(nameof(urls));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly IMemoryCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    private readonly IOptions<BillingOptions> _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc />
    public string PaymentInstructions => _options.Value.PaymentInstructions;

    /// <inheritdoc />
    public async Task<Result<BusinessBillingDto>> GetBusinessBillingAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<BusinessBillingDto>.NotFound();
        }

        var current = await _planLimits.GetForBusinessAsync(businessId, cancellationToken).ConfigureAwait(false);
        var planList = (await _plans.ListAsync(true, cancellationToken).ConfigureAwait(false)).OrderBy(p => p.SortOrder).Select(PlanAdminService.ToDto).ToList();
        var offers = (await _plans.ListOffersAsync(true, cancellationToken).ConfigureAwait(false)).Select(PlanAdminService.ToDto).ToList();
        return Result.Success(new BusinessBillingDto(
            business.Id, business.Name, business.Slug, current, planList, offers,
            await _billing.ListSubscriptionsAsync(businessId, cancellationToken).ConfigureAwait(false),
            await _billing.ListFeaturedAsync(businessId, cancellationToken).ConfigureAwait(false),
            await _billing.HasPendingSubscriptionAsync(businessId, cancellationToken).ConfigureAwait(false)));
    }

    /// <inheritdoc />
    public async Task<Result<string>> RequestSubscriptionAsync(Actor actor, Guid businessId, int planId, int months, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<string>.NotFound();
        }

        if (!BusinessSubscription.AllowedMonths.Contains(months))
        {
            return Result<string>.Invalid(ErrorMessages.DuracionNoPermitida);
        }

        var plan = await _plans.FindAsync(planId, cancellationToken).ConfigureAwait(false);
        if (plan is null || !plan.IsActive || plan.IsDefault || plan.MonthlyPriceCop <= 0)
        {
            return Result<string>.Invalid(ErrorMessages.ElPlanSeleccionadoNoEstaDisponible);
        }

        if (await _billing.HasPendingSubscriptionAsync(businessId, cancellationToken).ConfigureAwait(false))
        {
            return Result<string>.Invalid(ErrorMessages.YaTienesUnaOrdenDeSuscripcionPendienteDe);
        }

        var order = NewOrder(actor.UserId, business, OrderKind.Subscription, $"Plan {plan.Name} por {months} mes(es) — {business.Name}", plan.MonthlyPriceCop * months);
        _billing.AddOrder(order);
        _billing.AddSubscription(new BusinessSubscription
        {
            BusinessId = businessId,
            PlanId = plan.Id,
            Months = months,
            OrderId = order.Id,
            CreatedAt = _clock.UtcNow
        });
        await QueueOrderCreatedAsync(order, cancellationToken).ConfigureAwait(false);
        _audit.Record(actor, "billing.subscription-request", "BillingOrder", order.Id, new { plan.Code, months });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(order.DisplayNumber);
    }

    /// <inheritdoc />
    public async Task<Result<string>> RequestFeaturedAsync(Actor actor, Guid businessId, int offerId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<string>.NotFound();
        }

        if (business.Status != BusinessStatus.Published)
        {
            return Result<string>.Invalid(ErrorMessages.SoloLosNegociosPublicadosPuedenDestacarse);
        }

        var offer = await _plans.FindOfferAsync(offerId, cancellationToken).ConfigureAwait(false);
        if (offer is null || !offer.IsActive)
        {
            return Result<string>.Invalid(ErrorMessages.LaOfertaSeleccionadaNoEstaDisponible);
        }

        var order = NewOrder(actor.UserId, business, OrderKind.Featured, $"{offer.Name} ({offer.DurationDays} días) — {business.Name}", offer.PriceCop);
        _billing.AddOrder(order);
        _billing.AddFeatured(new FeaturedListing
        {
            BusinessId = businessId,
            OfferId = offer.Id,
            Scope = offer.Scope,
            DepartmentCode = offer.Scope == FeaturedScope.Department ? business.MunicipalityCode[..2] : null,
            MunicipalityCode = offer.Scope == FeaturedScope.Municipality ? business.MunicipalityCode : null,
            OrderId = order.Id,
            CreatedAt = _clock.UtcNow
        });
        await QueueOrderCreatedAsync(order, cancellationToken).ConfigureAwait(false);
        _audit.Record(actor, "billing.featured-request", "BillingOrder", order.Id, new { offer.Name });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(order.DisplayNumber);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<OrderRow>> ListMyOrdersAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _billing.ListOrdersForUserAsync(userId, cancellationToken);

    /// <inheritdoc />
    public Task<PagedResult<OrderRow>> SearchOrdersAsync(OrderStatus? status, OrderKind? kind, string? query, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return _billing.SearchOrdersAsync(status, kind, query?.Trim(), p, size, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result> ConfirmPaymentAsync(Actor actor, Guid orderId, ConfirmPaymentInput input, CancellationToken cancellationToken = default)
    {
        var order = await _billing.FindOrderAsync(orderId, cancellationToken).ConfigureAwait(false);
        if (order is null)
        {
            return Result.NotFound();
        }

        if (order.Status != OrderStatus.Pending)
        {
            return Result.Invalid(ErrorMessages.SoloSePuedenConfirmarOrdenesPendientes);
        }

        if (string.IsNullOrWhiteSpace(input.PaymentReference))
        {
            return Result.Invalid(ErrorMessages.IngresaLaReferenciaDelPago, nameof(ConfirmPaymentInput.PaymentReference));
        }

        var now = _clock.UtcNow;
        order.Status = OrderStatus.Paid;
        order.PaidAt = now;
        order.PaymentMethod = input.PaymentMethod;
        order.PaymentReference = input.PaymentReference.Trim();
        order.ConfirmedById = actor.UserId;
        order.Notes = string.IsNullOrWhiteSpace(input.Notes) ? order.Notes : input.Notes.Trim();

        switch (order.Kind)
        {
            case OrderKind.Subscription:
                var subscription = await _billing.FindSubscriptionByOrderAsync(order.Id, cancellationToken).ConfigureAwait(false);
                if (subscription is not null && subscription.Status == EntitlementStatus.PendingPayment)
                {
                    var latestEnd = await _billing.GetLatestActiveSubscriptionEndAsync(subscription.BusinessId, subscription.PlanId, now, cancellationToken).ConfigureAwait(false);
                    var start = latestEnd is { } end && end > now ? end : now;
                    subscription.StartsAt = start;
                    subscription.EndsAt = ColombiaTime.AddMonths(start, subscription.Months);
                    subscription.Status = EntitlementStatus.Active;
                }

                break;
            case OrderKind.Featured:
                var featured = await _billing.FindFeaturedByOrderAsync(order.Id, cancellationToken).ConfigureAwait(false);
                if (featured is not null && featured.Status == EntitlementStatus.PendingPayment)
                {
                    var latestEnd = await _billing.GetLatestActiveFeaturedEndAsync(featured.BusinessId, featured.Scope, now, cancellationToken).ConfigureAwait(false);
                    var start = latestEnd is { } end && end > now ? end : now;
                    featured.StartsAt = start;
                    featured.EndsAt = start.AddDays(featured.Offer.DurationDays);
                    featured.Status = EntitlementStatus.Active;
                }

                break;
            case OrderKind.Advertising:
                // Las campañas se activan desde la administración de publicidad una vez pagada la orden.
                break;
        }

        var user = await _users.FindByIdAsync(order.UserId, cancellationToken).ConfigureAwait(false);
        if (user is not null && EmailQueue.IsValidAddress(user.Email))
        {
            _emailQueue.Enqueue(user.Email, EmailTemplates.OrderPaid(user.DisplayName, order.DisplayNumber, order.Description, _urls.Billing()));
        }

        _audit.Record(actor, "billing.confirm-payment", "BillingOrder", order.Id, new { order.Number, order.AmountCop, input.PaymentMethod, input.PaymentReference });
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ConcurrencyConflictException)
        {
            // Dos administradores confirmaron (o uno canceló) la misma orden a la vez: solo cuenta la primera operación.
            return Result.Invalid(ErrorMessages.OtraPersonaProcesoEstaOrdenAlMismoTiempo);
        }

        InvalidateFeaturedCache();
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> CancelOrderAsync(Actor actor, Guid orderId, string? reason, CancellationToken cancellationToken = default)
    {
        var order = await _billing.FindOrderAsync(orderId, cancellationToken).ConfigureAwait(false);
        if (order is null || (!actor.IsAdmin && order.UserId != actor.UserId))
        {
            return Result.NotFound();
        }

        if (order.Status != OrderStatus.Pending)
        {
            return Result.Invalid(ErrorMessages.SoloSePuedenAnularOrdenesPendientes);
        }

        order.Status = OrderStatus.Cancelled;
        order.Notes = string.IsNullOrWhiteSpace(reason) ? order.Notes : reason.Trim();
        var subscription = await _billing.FindSubscriptionByOrderAsync(order.Id, cancellationToken).ConfigureAwait(false);
        if (subscription is not null)
        {
            subscription.Status = EntitlementStatus.Cancelled;
        }

        var featured = await _billing.FindFeaturedByOrderAsync(order.Id, cancellationToken).ConfigureAwait(false);
        if (featured is not null)
        {
            featured.Status = EntitlementStatus.Cancelled;
        }

        _audit.Record(actor, "billing.cancel-order", "BillingOrder", order.Id, new { reason });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    internal static void InvalidateFeaturedCache(IMemoryCache cache) => cache.Remove(FeaturedCacheKeys.Version);

    private void InvalidateFeaturedCache() => InvalidateFeaturedCache(_cache);

    private BillingOrder NewOrder(Guid userId, Business business, OrderKind kind, string description, long amount) => new()
    {
        UserId = userId,
        BusinessId = business.Id,
        Kind = kind,
        Description = description.Length > 300 ? description[..300] : description,
        AmountCop = amount,
        CreatedAt = _clock.UtcNow
    };

    private async Task QueueOrderCreatedAsync(BillingOrder order, CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(order.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return;
        }

        // El número de orden se asigna en la base de datos: el correo incluye el identificador al guardarse.
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _emailQueue.Enqueue(user.Email, EmailTemplates.OrderCreated(user.DisplayName, order.DisplayNumber, order.Description, order.AmountCop, PaymentInstructions, _urls.Billing()));
    }
}

/// <summary>Claves de caché de los destacados.</summary>
public static class FeaturedCacheKeys
{
    /// <summary>Versión.</summary>
    public const string Version = "featured:version";
}

/// <summary>Administración de planes y ofertas.</summary>
public interface IPlanAdminService
{
    /// <summary>Lista los planes.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<PlanDto>> ListPlansAsync(CancellationToken cancellationToken = default);

    /// <summary>Obtiene un plan para editarlo.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<PlanInput?> GetPlanAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Crea o actualiza un plan.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SavePlanAsync(Actor actor, int? id, PlanInput input, CancellationToken cancellationToken = default);

    /// <summary>Lista las ofertas.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<FeaturedOfferDto>> ListOffersAsync(CancellationToken cancellationToken = default);

    /// <summary>Obtiene una oferta para editarla.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<FeaturedOfferInput?> GetOfferAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Crea o actualiza una oferta.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SaveOfferAsync(Actor actor, int? id, FeaturedOfferInput input, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IPlanAdminService"/>.</summary>
/// <param name="plans">Dependencia <see cref="IPlanRepository"/>.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
public sealed class PlanAdminService(IPlanRepository plans, IAuditService audit, IUnitOfWork unitOfWork) : IPlanAdminService
{
    private readonly IPlanRepository _plans = plans ?? throw new ArgumentNullException(nameof(plans));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlanDto>> ListPlansAsync(CancellationToken cancellationToken = default) =>
        (await _plans.ListAsync(false, cancellationToken).ConfigureAwait(false)).OrderBy(p => p.SortOrder).Select(ToDto).ToList();

    /// <inheritdoc />
    public async Task<PlanInput?> GetPlanAsync(int id, CancellationToken cancellationToken = default)
    {
        var plan = await _plans.FindAsync(id, cancellationToken).ConfigureAwait(false);
        return plan is null ? null : new PlanInput
        {
            Code = plan.Code,
            Name = plan.Name,
            Description = plan.Description,
            MonthlyPriceCop = plan.MonthlyPriceCop,
            MaxGalleryPhotos = plan.MaxGalleryPhotos,
            MaxServices = plan.MaxServices,
            IncludesAnalytics = plan.IncludesAnalytics,
            SearchBoost = plan.SearchBoost,
            MaxProductImages = plan.MaxProductImages,
            AllowsReviewPhotos = plan.AllowsReviewPhotos,
            GalleryLayouts = plan.GalleryLayouts,
            SearchEngineVisibility = plan.SearchEngineVisibility,
            MaxProductCategories = plan.MaxProductCategories,
            IsActive = plan.IsActive,
            SortOrder = plan.SortOrder
        };
    }

    /// <inheritdoc />
    public async Task<Result> SavePlanAsync(Actor actor, int? id, PlanInput input, CancellationToken cancellationToken = default)
    {
        var code = input.Code?.Trim().ToLowerInvariant() ?? string.Empty;
        if (await _plans.CodeExistsAsync(code, id, cancellationToken).ConfigureAwait(false))
        {
            return Result.Invalid(ErrorMessages.YaExisteUnPlanConEsteCodigo, nameof(PlanInput.Code));
        }

        SubscriptionPlan plan;
        if (id is { } existingId)
        {
            plan = await _plans.FindAsync(existingId, cancellationToken).ConfigureAwait(false) ?? throw new InvalidOperationException(ErrorMessages.Format(ErrorMessages.NoExisteElPlan, existingId));
            if (plan.IsDefault && !input.IsActive)
            {
                return Result.Invalid(ErrorMessages.ElPlanPredeterminadoNoPuedeDesactivarse, nameof(PlanInput.IsActive));
            }
        }
        else
        {
            plan = new SubscriptionPlan();
            _plans.Add(plan);
        }

        plan.Code = code;
        plan.Name = input.Name.Trim();
        plan.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        plan.MonthlyPriceCop = plan.IsDefault ? 0 : input.MonthlyPriceCop;
        plan.MaxGalleryPhotos = input.MaxGalleryPhotos;
        plan.MaxServices = input.MaxServices;
        plan.IncludesAnalytics = input.IncludesAnalytics;
        plan.SearchBoost = input.SearchBoost;
        plan.MaxProductImages = input.MaxProductImages;
        plan.AllowsReviewPhotos = input.AllowsReviewPhotos;
        plan.GalleryLayouts = Math.Clamp(input.GalleryLayouts, 1, GalleryLayouts.All.Length);
        plan.SearchEngineVisibility = input.SearchEngineVisibility;
        plan.MaxProductCategories = input.MaxProductCategories;
        plan.IsActive = input.IsActive;
        plan.SortOrder = input.SortOrder;
        _audit.Record(actor, id is null ? "plan.create" : "plan.update", "SubscriptionPlan", plan.Code);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FeaturedOfferDto>> ListOffersAsync(CancellationToken cancellationToken = default) =>
        (await _plans.ListOffersAsync(false, cancellationToken).ConfigureAwait(false)).Select(ToDto).ToList();

    /// <inheritdoc />
    public async Task<FeaturedOfferInput?> GetOfferAsync(int id, CancellationToken cancellationToken = default)
    {
        var offer = await _plans.FindOfferAsync(id, cancellationToken).ConfigureAwait(false);
        return offer is null ? null : new FeaturedOfferInput
        {
            Name = offer.Name,
            Scope = offer.Scope,
            DurationDays = offer.DurationDays,
            PriceCop = offer.PriceCop,
            IsActive = offer.IsActive
        };
    }

    /// <inheritdoc />
    public async Task<Result> SaveOfferAsync(Actor actor, int? id, FeaturedOfferInput input, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(input.Scope))
        {
            return Result.Invalid(ErrorMessages.AmbitoInvalido, nameof(FeaturedOfferInput.Scope));
        }

        FeaturedOffer offer;
        if (id is { } existingId)
        {
            offer = await _plans.FindOfferAsync(existingId, cancellationToken).ConfigureAwait(false) ?? throw new InvalidOperationException(ErrorMessages.Format(ErrorMessages.NoExisteLaOferta, existingId));
        }
        else
        {
            offer = new FeaturedOffer();
            _plans.AddOffer(offer);
        }

        offer.Name = input.Name.Trim();
        offer.Scope = input.Scope;
        offer.DurationDays = input.DurationDays;
        offer.PriceCop = input.PriceCop;
        offer.IsActive = input.IsActive;
        _audit.Record(actor, id is null ? "featured-offer.create" : "featured-offer.update", "FeaturedOffer", offer.Name);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    internal static PlanDto ToDto(SubscriptionPlan p) =>
        new(p.Id, p.Code, p.Name, p.Description, p.MonthlyPriceCop, p.MaxGalleryPhotos, p.MaxServices, p.IncludesAnalytics, p.SearchBoost, p.IsDefault, p.IsActive, p.SortOrder)
        {
            MaxProductImages = p.MaxProductImages,
            AllowsReviewPhotos = p.AllowsReviewPhotos,
            GalleryLayouts = p.GalleryLayouts,
            SearchEngineVisibility = p.SearchEngineVisibility,
            MaxProductCategories = p.MaxProductCategories
        };

    internal static FeaturedOfferDto ToDto(FeaturedOffer o) => new(o.Id, o.Name, o.Scope, o.DurationDays, o.PriceCop, o.IsActive);
}
