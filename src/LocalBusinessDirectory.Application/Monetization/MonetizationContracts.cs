using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Monetization;

namespace LocalBusinessDirectory.Application.Monetization;

public sealed record PlanLimits(int PlanId, string PlanCode, string PlanName, int MaxGalleryPhotos, int MaxServices, bool IncludesAnalytics, int SearchBoost, DateTime? EndsAt);

public sealed record PlanDto(int Id, string Code, string Name, string? Description, long MonthlyPriceCop, int MaxGalleryPhotos, int MaxServices, bool IncludesAnalytics, int SearchBoost, bool IsDefault, bool IsActive, int SortOrder);

public sealed record FeaturedOfferDto(int Id, string Name, FeaturedScope Scope, int DurationDays, long PriceCop, bool IsActive);

public sealed record OrderRow(Guid Id, string Number, OrderKind Kind, string Description, long AmountCop, OrderStatus Status, DateTime CreatedAt, DateTime? PaidAt, string? BusinessName, string? BusinessSlug, string UserEmail, PaymentMethod? PaymentMethod, string? PaymentReference);

public sealed record SubscriptionRow(Guid Id, string PlanName, int Months, EntitlementStatus Status, DateTime? StartsAt, DateTime? EndsAt, string OrderNumber);

public sealed record FeaturedRow(Guid Id, string OfferName, FeaturedScope Scope, EntitlementStatus Status, DateTime? StartsAt, DateTime? EndsAt, string OrderNumber);

public sealed record BusinessBillingDto(Guid BusinessId, string BusinessName, string Slug, PlanLimits CurrentPlan, IReadOnlyList<PlanDto> Plans, IReadOnlyList<FeaturedOfferDto> FeaturedOffers, IReadOnlyList<SubscriptionRow> Subscriptions, IReadOnlyList<FeaturedRow> Featured, bool HasPendingSubscriptionOrder);

public sealed class PlanInput
{
    [Required, StringLength(30, MinimumLength = 2), RegularExpression("^[a-z0-9-]+$", ErrorMessage = "Usa minúsculas, números y guiones.")]
    [Display(Name = "Código")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(60, MinimumLength = 2)]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Range(0, 100_000_000)]
    [Display(Name = "Precio mensual (COP)")]
    public long MonthlyPriceCop { get; set; }

    [Range(0, 500)]
    [Display(Name = "Máximo de fotos")]
    public int MaxGalleryPhotos { get; set; }

    [Range(0, 1000)]
    [Display(Name = "Máximo de servicios")]
    public int MaxServices { get; set; }

    [Display(Name = "Incluye estadísticas avanzadas")]
    public bool IncludesAnalytics { get; set; }

    [Range(0, 10)]
    [Display(Name = "Impulso en búsqueda")]
    public int SearchBoost { get; set; }

    [Display(Name = "Activo")]
    public bool IsActive { get; set; } = true;

    [Range(0, 100)]
    [Display(Name = "Orden")]
    public int SortOrder { get; set; }
}

public sealed class FeaturedOfferInput
{
    [Required, StringLength(80, MinimumLength = 2)]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Ámbito")]
    public FeaturedScope Scope { get; set; } = FeaturedScope.Municipality;

    [Range(1, 365)]
    [Display(Name = "Duración (días)")]
    public int DurationDays { get; set; } = 30;

    [Range(0, 100_000_000)]
    [Display(Name = "Precio (COP)")]
    public long PriceCop { get; set; }

    [Display(Name = "Activa")]
    public bool IsActive { get; set; } = true;
}

public sealed class ConfirmPaymentInput
{
    [Display(Name = "Método de pago")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;

    [Required(ErrorMessage = "Ingresa la referencia del pago.")]
    [StringLength(100)]
    [Display(Name = "Referencia")]
    public string PaymentReference { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Notas")]
    public string? Notes { get; set; }
}

public sealed class BillingOptions
{
    public const string SectionName = "Billing";

    public string PaymentInstructions { get; set; } =
        "Realiza una transferencia o consignación a la cuenta indicada por el directorio y envía el comprobante a pagos@directorio.co.";
}

public interface IPlanRepository
{
    Task<IReadOnlyList<SubscriptionPlan>> ListAsync(bool activeOnly, CancellationToken cancellationToken = default);
    Task<SubscriptionPlan?> FindAsync(int id, CancellationToken cancellationToken = default);
    Task<SubscriptionPlan> GetDefaultAsync(CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken cancellationToken = default);
    void Add(SubscriptionPlan plan);
    Task<IReadOnlyList<FeaturedOffer>> ListOffersAsync(bool activeOnly, CancellationToken cancellationToken = default);
    Task<FeaturedOffer?> FindOfferAsync(int id, CancellationToken cancellationToken = default);
    void AddOffer(FeaturedOffer offer);
}

public interface IBillingRepository
{
    void AddOrder(BillingOrder order);
    void AddSubscription(BusinessSubscription subscription);
    void AddFeatured(FeaturedListing listing);
    Task<BillingOrder?> FindOrderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BusinessSubscription?> FindSubscriptionByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<FeaturedListing?> FindFeaturedByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<SubscriptionPlan?> GetCurrentPlanAsync(Guid businessId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<DateTime?> GetCurrentSubscriptionEndAsync(Guid businessId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<DateTime?> GetLatestActiveSubscriptionEndAsync(Guid businessId, int planId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<DateTime?> GetLatestActiveFeaturedEndAsync(Guid businessId, FeaturedScope scope, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<bool> HasPendingSubscriptionAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SubscriptionRow>> ListSubscriptionsAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FeaturedRow>> ListFeaturedAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderRow>> ListOrdersForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderRow>> SearchOrdersAsync(OrderStatus? status, OrderKind? kind, string? query, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> ExpireSubscriptionsAsync(DateTime utcNow, CancellationToken cancellationToken = default);
    Task<int> ExpireFeaturedAsync(DateTime utcNow, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusinessSubscription>> ListExpiringUnnotifiedAsync(DateTime utcNow, DateTime untilUtc, CancellationToken cancellationToken = default);
}
