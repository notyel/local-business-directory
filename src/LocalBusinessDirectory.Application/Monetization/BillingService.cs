using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Monetization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Monetization;

public interface IPlanLimitService
{
    Task<PlanLimits> GetForBusinessAsync(Guid businessId, CancellationToken cancellationToken = default);
}

public sealed class PlanLimitService(IBillingRepository billing, IPlanRepository plans, IClock clock) : IPlanLimitService
{
    public async Task<PlanLimits> GetForBusinessAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var plan = await billing.GetCurrentPlanAsync(businessId, now, cancellationToken);
        if (plan is not null)
        {
            var endsAt = await billing.GetCurrentSubscriptionEndAsync(businessId, now, cancellationToken);
            return ToLimits(plan, endsAt);
        }

        return ToLimits(await plans.GetDefaultAsync(cancellationToken), null);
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

public interface IBillingService
{
    Task<Result<BusinessBillingDto>> GetBusinessBillingAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
    Task<Result<string>> RequestSubscriptionAsync(Actor actor, Guid businessId, int planId, int months, CancellationToken cancellationToken = default);
    Task<Result<string>> RequestFeaturedAsync(Actor actor, Guid businessId, int offerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderRow>> ListMyOrdersAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderRow>> SearchOrdersAsync(OrderStatus? status, OrderKind? kind, string? query, int page, CancellationToken cancellationToken = default);
    Task<Result> ConfirmPaymentAsync(Actor actor, Guid orderId, ConfirmPaymentInput input, CancellationToken cancellationToken = default);
    Task<Result> CancelOrderAsync(Actor actor, Guid orderId, string? reason, CancellationToken cancellationToken = default);
    string PaymentInstructions { get; }
}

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
    public string PaymentInstructions => options.Value.PaymentInstructions;

    public async Task<Result<BusinessBillingDto>> GetBusinessBillingAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<BusinessBillingDto>.NotFound();
        }

        var current = await planLimits.GetForBusinessAsync(businessId, cancellationToken);
        var planList = (await plans.ListAsync(true, cancellationToken)).OrderBy(p => p.SortOrder).Select(PlanAdminService.ToDto).ToList();
        var offers = (await plans.ListOffersAsync(true, cancellationToken)).Select(PlanAdminService.ToDto).ToList();
        return Result.Success(new BusinessBillingDto(
            business.Id, business.Name, business.Slug, current, planList, offers,
            await billing.ListSubscriptionsAsync(businessId, cancellationToken),
            await billing.ListFeaturedAsync(businessId, cancellationToken),
            await billing.HasPendingSubscriptionAsync(businessId, cancellationToken)));
    }

    public async Task<Result<string>> RequestSubscriptionAsync(Actor actor, Guid businessId, int planId, int months, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<string>.NotFound();
        }

        if (!BusinessSubscription.AllowedMonths.Contains(months))
        {
            return Result<string>.Invalid("Duración no permitida.");
        }

        var plan = await plans.FindAsync(planId, cancellationToken);
        if (plan is null || !plan.IsActive || plan.IsDefault || plan.MonthlyPriceCop <= 0)
        {
            return Result<string>.Invalid("El plan seleccionado no está disponible.");
        }

        if (await billing.HasPendingSubscriptionAsync(businessId, cancellationToken))
        {
            return Result<string>.Invalid("Ya tienes una orden de suscripción pendiente de pago para este negocio. Págala o anúlala antes de crear otra.");
        }

        var order = NewOrder(actor.UserId, business, OrderKind.Subscription, $"Plan {plan.Name} por {months} mes(es) — {business.Name}", plan.MonthlyPriceCop * months);
        billing.AddOrder(order);
        billing.AddSubscription(new BusinessSubscription
        {
            BusinessId = businessId,
            PlanId = plan.Id,
            Months = months,
            OrderId = order.Id,
            CreatedAt = clock.UtcNow
        });
        await QueueOrderCreatedAsync(order, cancellationToken);
        audit.Record(actor, "billing.subscription-request", "BillingOrder", order.Id, new { plan.Code, months });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(order.DisplayNumber);
    }

    public async Task<Result<string>> RequestFeaturedAsync(Actor actor, Guid businessId, int offerId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<string>.NotFound();
        }

        if (business.Status != BusinessStatus.Published)
        {
            return Result<string>.Invalid("Solo los negocios publicados pueden destacarse.");
        }

        var offer = await plans.FindOfferAsync(offerId, cancellationToken);
        if (offer is null || !offer.IsActive)
        {
            return Result<string>.Invalid("La oferta seleccionada no está disponible.");
        }

        var order = NewOrder(actor.UserId, business, OrderKind.Featured, $"{offer.Name} ({offer.DurationDays} días) — {business.Name}", offer.PriceCop);
        billing.AddOrder(order);
        billing.AddFeatured(new FeaturedListing
        {
            BusinessId = businessId,
            OfferId = offer.Id,
            Scope = offer.Scope,
            DepartmentCode = offer.Scope == FeaturedScope.Department ? business.MunicipalityCode[..2] : null,
            MunicipalityCode = offer.Scope == FeaturedScope.Municipality ? business.MunicipalityCode : null,
            OrderId = order.Id,
            CreatedAt = clock.UtcNow
        });
        await QueueOrderCreatedAsync(order, cancellationToken);
        audit.Record(actor, "billing.featured-request", "BillingOrder", order.Id, new { offer.Name });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(order.DisplayNumber);
    }

    public Task<IReadOnlyList<OrderRow>> ListMyOrdersAsync(Guid userId, CancellationToken cancellationToken = default) =>
        billing.ListOrdersForUserAsync(userId, cancellationToken);

    public Task<PagedResult<OrderRow>> SearchOrdersAsync(OrderStatus? status, OrderKind? kind, string? query, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return billing.SearchOrdersAsync(status, kind, query?.Trim(), p, size, cancellationToken);
    }

    public async Task<Result> ConfirmPaymentAsync(Actor actor, Guid orderId, ConfirmPaymentInput input, CancellationToken cancellationToken = default)
    {
        var order = await billing.FindOrderAsync(orderId, cancellationToken);
        if (order is null)
        {
            return Result.NotFound();
        }

        if (order.Status != OrderStatus.Pending)
        {
            return Result.Invalid("Solo se pueden confirmar órdenes pendientes.");
        }

        if (string.IsNullOrWhiteSpace(input.PaymentReference))
        {
            return Result.Invalid("Ingresa la referencia del pago.", nameof(ConfirmPaymentInput.PaymentReference));
        }

        var now = clock.UtcNow;
        order.Status = OrderStatus.Paid;
        order.PaidAt = now;
        order.PaymentMethod = input.PaymentMethod;
        order.PaymentReference = input.PaymentReference.Trim();
        order.ConfirmedById = actor.UserId;
        order.Notes = string.IsNullOrWhiteSpace(input.Notes) ? order.Notes : input.Notes.Trim();

        switch (order.Kind)
        {
            case OrderKind.Subscription:
                var subscription = await billing.FindSubscriptionByOrderAsync(order.Id, cancellationToken);
                if (subscription is not null && subscription.Status == EntitlementStatus.PendingPayment)
                {
                    var latestEnd = await billing.GetLatestActiveSubscriptionEndAsync(subscription.BusinessId, subscription.PlanId, now, cancellationToken);
                    var start = latestEnd is { } end && end > now ? end : now;
                    subscription.StartsAt = start;
                    subscription.EndsAt = start.AddMonths(subscription.Months);
                    subscription.Status = EntitlementStatus.Active;
                }

                break;
            case OrderKind.Featured:
                var featured = await billing.FindFeaturedByOrderAsync(order.Id, cancellationToken);
                if (featured is not null && featured.Status == EntitlementStatus.PendingPayment)
                {
                    var latestEnd = await billing.GetLatestActiveFeaturedEndAsync(featured.BusinessId, featured.Scope, now, cancellationToken);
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

        var user = await users.FindByIdAsync(order.UserId, cancellationToken);
        if (user is not null && EmailQueue.IsValidAddress(user.Email))
        {
            emailQueue.Enqueue(user.Email, EmailTemplates.OrderPaid(user.DisplayName, order.DisplayNumber, order.Description, urls.Billing()));
        }

        audit.Record(actor, "billing.confirm-payment", "BillingOrder", order.Id, new { order.Number, order.AmountCop, input.PaymentMethod, input.PaymentReference });
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Dos administradores confirmaron (o uno canceló) la misma orden a la vez: solo cuenta la primera operación.
            return Result.Invalid("Otra persona procesó esta orden al mismo tiempo. Recarga la página para ver su estado.");
        }

        InvalidateFeaturedCache();
        return Result.Success();
    }

    public async Task<Result> CancelOrderAsync(Actor actor, Guid orderId, string? reason, CancellationToken cancellationToken = default)
    {
        var order = await billing.FindOrderAsync(orderId, cancellationToken);
        if (order is null || (!actor.IsAdmin && order.UserId != actor.UserId))
        {
            return Result.NotFound();
        }

        if (order.Status != OrderStatus.Pending)
        {
            return Result.Invalid("Solo se pueden anular órdenes pendientes.");
        }

        order.Status = OrderStatus.Cancelled;
        order.Notes = string.IsNullOrWhiteSpace(reason) ? order.Notes : reason.Trim();
        var subscription = await billing.FindSubscriptionByOrderAsync(order.Id, cancellationToken);
        if (subscription is not null)
        {
            subscription.Status = EntitlementStatus.Cancelled;
        }

        var featured = await billing.FindFeaturedByOrderAsync(order.Id, cancellationToken);
        if (featured is not null)
        {
            featured.Status = EntitlementStatus.Cancelled;
        }

        audit.Record(actor, "billing.cancel-order", "BillingOrder", order.Id, new { reason });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    internal static void InvalidateFeaturedCache(IMemoryCache cache) => cache.Remove(FeaturedCacheKeys.Version);

    private void InvalidateFeaturedCache() => InvalidateFeaturedCache(cache);

    private BillingOrder NewOrder(Guid userId, Business business, OrderKind kind, string description, long amount) => new()
    {
        UserId = userId,
        BusinessId = business.Id,
        Kind = kind,
        Description = description.Length > 300 ? description[..300] : description,
        AmountCop = amount,
        CreatedAt = clock.UtcNow
    };

    private async Task QueueOrderCreatedAsync(BillingOrder order, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(order.UserId, cancellationToken);
        if (user is null)
        {
            return;
        }

        // El número de orden se asigna en la base de datos: el correo incluye el identificador al guardarse.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        emailQueue.Enqueue(user.Email, EmailTemplates.OrderCreated(user.DisplayName, order.DisplayNumber, order.Description, order.AmountCop, PaymentInstructions, urls.Billing()));
    }
}

public static class FeaturedCacheKeys
{
    public const string Version = "featured:version";
}

public interface IPlanAdminService
{
    Task<IReadOnlyList<PlanDto>> ListPlansAsync(CancellationToken cancellationToken = default);
    Task<PlanInput?> GetPlanAsync(int id, CancellationToken cancellationToken = default);
    Task<Result> SavePlanAsync(Actor actor, int? id, PlanInput input, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FeaturedOfferDto>> ListOffersAsync(CancellationToken cancellationToken = default);
    Task<FeaturedOfferInput?> GetOfferAsync(int id, CancellationToken cancellationToken = default);
    Task<Result> SaveOfferAsync(Actor actor, int? id, FeaturedOfferInput input, CancellationToken cancellationToken = default);
}

public sealed class PlanAdminService(IPlanRepository plans, IAuditService audit, IUnitOfWork unitOfWork) : IPlanAdminService
{
    public async Task<IReadOnlyList<PlanDto>> ListPlansAsync(CancellationToken cancellationToken = default) =>
        (await plans.ListAsync(false, cancellationToken)).OrderBy(p => p.SortOrder).Select(ToDto).ToList();

    public async Task<PlanInput?> GetPlanAsync(int id, CancellationToken cancellationToken = default)
    {
        var plan = await plans.FindAsync(id, cancellationToken);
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

    public async Task<Result> SavePlanAsync(Actor actor, int? id, PlanInput input, CancellationToken cancellationToken = default)
    {
        var code = input.Code?.Trim().ToLowerInvariant() ?? string.Empty;
        if (await plans.CodeExistsAsync(code, id, cancellationToken))
        {
            return Result.Invalid("Ya existe un plan con este código.", nameof(PlanInput.Code));
        }

        SubscriptionPlan plan;
        if (id is { } existingId)
        {
            plan = await plans.FindAsync(existingId, cancellationToken) ?? throw new InvalidOperationException();
            if (plan.IsDefault && !input.IsActive)
            {
                return Result.Invalid("El plan predeterminado no puede desactivarse.", nameof(PlanInput.IsActive));
            }
        }
        else
        {
            plan = new SubscriptionPlan();
            plans.Add(plan);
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
        audit.Record(actor, id is null ? "plan.create" : "plan.update", "SubscriptionPlan", plan.Code);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<FeaturedOfferDto>> ListOffersAsync(CancellationToken cancellationToken = default) =>
        (await plans.ListOffersAsync(false, cancellationToken)).Select(ToDto).ToList();

    public async Task<FeaturedOfferInput?> GetOfferAsync(int id, CancellationToken cancellationToken = default)
    {
        var offer = await plans.FindOfferAsync(id, cancellationToken);
        return offer is null ? null : new FeaturedOfferInput
        {
            Name = offer.Name,
            Scope = offer.Scope,
            DurationDays = offer.DurationDays,
            PriceCop = offer.PriceCop,
            IsActive = offer.IsActive
        };
    }

    public async Task<Result> SaveOfferAsync(Actor actor, int? id, FeaturedOfferInput input, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(input.Scope))
        {
            return Result.Invalid("Ámbito inválido.", nameof(FeaturedOfferInput.Scope));
        }

        FeaturedOffer offer;
        if (id is { } existingId)
        {
            offer = await plans.FindOfferAsync(existingId, cancellationToken) ?? throw new InvalidOperationException();
        }
        else
        {
            offer = new FeaturedOffer();
            plans.AddOffer(offer);
        }

        offer.Name = input.Name.Trim();
        offer.Scope = input.Scope;
        offer.DurationDays = input.DurationDays;
        offer.PriceCop = input.PriceCop;
        offer.IsActive = input.IsActive;
        audit.Record(actor, id is null ? "featured-offer.create" : "featured-offer.update", "FeaturedOffer", offer.Name);
        await unitOfWork.SaveChangesAsync(cancellationToken);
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
