using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Monetization;

public class SubscriptionPlan
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long MonthlyPriceCop { get; set; }
    public int MaxGalleryPhotos { get; set; }
    public int MaxServices { get; set; }
    public bool IncludesAnalytics { get; set; }
    public int SearchBoost { get; set; }

    /// <summary>Fotos por producto o servicio (0 = sin fotos en el catálogo).</summary>
    public int MaxProductImages { get; set; }

    /// <summary>Los clientes pueden adjuntar fotos a sus reseñas mientras el plan esté activo.</summary>
    public bool AllowsReviewPhotos { get; set; }

    /// <summary>Cuántas plantillas de galería puede elegir el negocio (ver <c>GalleryLayouts</c>).</summary>
    public int GalleryLayouts { get; set; } = 1;

    /// <summary>Categorías propias que el negocio puede crear para ordenar su menú (0 = sin categorías).</summary>
    public int MaxProductCategories { get; set; }

    /// <summary>Visibilidad en buscadores: datos estructurados completos (catálogo, calificación, fotos) y prioridad en el sitemap.</summary>
    public bool SearchEngineVisibility { get; set; }

    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

/// <summary>Estado común de productos con vigencia (suscripciones y destacados).</summary>
public enum EntitlementStatus
{
    PendingPayment = 1,
    Active = 2,
    Expired = 3,
    Cancelled = 4
}

public class BusinessSubscription : Entity
{
    public static readonly int[] AllowedMonths = [1, 3, 6, 12];

    public Guid BusinessId { get; set; }
    public int PlanId { get; set; }
    public int Months { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public EntitlementStatus Status { get; set; } = EntitlementStatus.PendingPayment;
    public Guid OrderId { get; set; }
    public DateTime? ExpiryNotifiedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Business Business { get; set; } = null!;
    public SubscriptionPlan Plan { get; set; } = null!;
    public BillingOrder Order { get; set; } = null!;

    public bool IsCurrent(DateTime utcNow) =>
        Status == EntitlementStatus.Active && StartsAt <= utcNow && EndsAt > utcNow;
}

public enum FeaturedScope
{
    National = 1,
    Department = 2,
    Municipality = 3
}

public class FeaturedOffer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public FeaturedScope Scope { get; set; }
    public int DurationDays { get; set; }
    public long PriceCop { get; set; }
    public bool IsActive { get; set; } = true;
}

public class FeaturedListing : Entity
{
    public Guid BusinessId { get; set; }
    public int OfferId { get; set; }
    public FeaturedScope Scope { get; set; }
    public string? DepartmentCode { get; set; }
    public string? MunicipalityCode { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public EntitlementStatus Status { get; set; } = EntitlementStatus.PendingPayment;
    public Guid OrderId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Business Business { get; set; } = null!;
    public FeaturedOffer Offer { get; set; } = null!;
    public BillingOrder Order { get; set; } = null!;
}

public enum AdSlot
{
    HomeBanner = 1,
    SearchResults = 2,
    BusinessDetail = 3
}

public enum AdStatus
{
    Draft = 1,
    Active = 2,
    Paused = 3,
    Ended = 4
}

public class AdCampaign : Entity, IAuditable
{
    public Guid? AdvertiserBusinessId { get; set; }
    public string AdvertiserName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }
    public string? ImageKey { get; set; }
    public string TargetUrl { get; set; } = string.Empty;
    public AdSlot Slot { get; set; }
    public string? DepartmentCode { get; set; }
    public int? CategoryId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public AdStatus Status { get; set; } = AdStatus.Draft;
    public long Impressions { get; set; }
    public long Clicks { get; set; }
    public long? PriceCop { get; set; }
    public Guid? OrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Business? AdvertiserBusiness { get; set; }
    public Category? Category { get; set; }
    public BillingOrder? Order { get; set; }
}

public enum OrderKind
{
    Subscription = 1,
    Featured = 2,
    Advertising = 3
}

public enum OrderStatus
{
    Pending = 1,
    Paid = 2,
    Cancelled = 3
}

public enum PaymentMethod
{
    BankTransfer = 1,
    Cash = 2,
    Other = 3
}

public class BillingOrder : Entity
{
    /// <summary>Versión de la fila (xmin de PostgreSQL): una orden no se confirma ni se cancela dos veces en paralelo.</summary>
    public uint RowVersion { get; set; }

    public long Number { get; set; }
    public Guid UserId { get; set; }
    public Guid? BusinessId { get; set; }
    public OrderKind Kind { get; set; }
    public string Description { get; set; } = string.Empty;
    public long AmountCop { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public PaymentMethod? PaymentMethod { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime? PaidAt { get; set; }
    public Guid? ConfirmedById { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public Business? Business { get; set; }

    public string DisplayNumber => FormatNumber(Number);

    public static string FormatNumber(long number) => $"ORD-{number:D6}";
}
