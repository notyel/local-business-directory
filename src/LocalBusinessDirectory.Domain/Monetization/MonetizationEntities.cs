using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Monetization;

/// <summary>Plan de suscripción.</summary>
public class SubscriptionPlan
{
    /// <summary>Identificador.</summary>
    public int Id { get; set; }

    /// <summary>Código.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string? Description { get; set; }

    /// <summary>Precio mensual en pesos colombianos.</summary>
    public long MonthlyPriceCop { get; set; }

    /// <summary>Máximo de fotos en la galería.</summary>
    public int MaxGalleryPhotos { get; set; }

    /// <summary>Máximo de productos y servicios.</summary>
    public int MaxServices { get; set; }

    /// <summary>Si incluye estadísticas avanzadas.</summary>
    public bool IncludesAnalytics { get; set; }

    /// <summary>Impulso en los resultados.</summary>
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

    /// <summary>Si es el predeterminado.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Si está activo.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Posición en el orden.</summary>
    public int SortOrder { get; set; }
}

/// <summary>Estado común de productos con vigencia (suscripciones y destacados).</summary>
public enum EntitlementStatus
{
    /// <summary>Pendiente de pago.</summary>
    PendingPayment = 1,

    /// <summary>Vigente.</summary>
    Active = 2,

    /// <summary>Vencido.</summary>
    Expired = 3,

    /// <summary>Anulado.</summary>
    Cancelled = 4
}

/// <summary>Suscripción de un negocio a un plan.</summary>
public class BusinessSubscription : Entity
{
    /// <summary>Duraciones permitidas, en meses.</summary>
    public static readonly int[] AllowedMonths = [1, 3, 6, 12];

    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Identificador del plan.</summary>
    public int PlanId { get; set; }

    /// <summary>Meses.</summary>
    public int Months { get; set; }

    /// <summary>Inicio de la vigencia (UTC).</summary>
    public DateTime? StartsAt { get; set; }

    /// <summary>Fin de la vigencia (UTC).</summary>
    public DateTime? EndsAt { get; set; }

    /// <summary>Estado.</summary>
    public EntitlementStatus Status { get; set; } = EntitlementStatus.PendingPayment;

    /// <summary>Identificador de la orden.</summary>
    public Guid OrderId { get; set; }

    /// <summary>Momento en que se avisó el vencimiento (UTC).</summary>
    public DateTime? ExpiryNotifiedAt { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Negocio.</summary>
    public Business Business { get; set; } = null!;

    /// <summary>Plan.</summary>
    public SubscriptionPlan Plan { get; set; } = null!;

    /// <summary>Orden de cobro.</summary>
    public BillingOrder Order { get; set; } = null!;

    /// <summary>Indica si la suscripción está vigente.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public bool IsCurrent(DateTime utcNow) =>
        Status == EntitlementStatus.Active && StartsAt <= utcNow && EndsAt > utcNow;
}

/// <summary>Ámbito geográfico de un destacado.</summary>
public enum FeaturedScope
{
    /// <summary>Todo el país.</summary>
    National = 1,

    /// <summary>Departamento.</summary>
    Department = 2,

    /// <summary>Municipio.</summary>
    Municipality = 3
}

/// <summary>Oferta para destacar un negocio.</summary>
public class FeaturedOffer
{
    /// <summary>Identificador.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Ámbito.</summary>
    public FeaturedScope Scope { get; set; }

    /// <summary>Duración en días.</summary>
    public int DurationDays { get; set; }

    /// <summary>Precio en pesos colombianos.</summary>
    public long PriceCop { get; set; }

    /// <summary>Si está activo.</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>Negocio destacado durante un periodo.</summary>
public class FeaturedListing : Entity
{
    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Identificador de la oferta.</summary>
    public int OfferId { get; set; }

    /// <summary>Ámbito.</summary>
    public FeaturedScope Scope { get; set; }

    /// <summary>Código DIVIPOLA del departamento.</summary>
    public string? DepartmentCode { get; set; }

    /// <summary>Código DIVIPOLA del municipio.</summary>
    public string? MunicipalityCode { get; set; }

    /// <summary>Inicio de la vigencia (UTC).</summary>
    public DateTime? StartsAt { get; set; }

    /// <summary>Fin de la vigencia (UTC).</summary>
    public DateTime? EndsAt { get; set; }

    /// <summary>Estado.</summary>
    public EntitlementStatus Status { get; set; } = EntitlementStatus.PendingPayment;

    /// <summary>Identificador de la orden.</summary>
    public Guid OrderId { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Negocio.</summary>
    public Business Business { get; set; } = null!;

    /// <summary>Oferta.</summary>
    public FeaturedOffer Offer { get; set; } = null!;

    /// <summary>Orden de cobro.</summary>
    public BillingOrder Order { get; set; } = null!;
}

/// <summary>Espacio publicitario del sitio.</summary>
public enum AdSlot
{
    /// <summary>Banner de inicio.</summary>
    HomeBanner = 1,

    /// <summary>Resultados de búsqueda.</summary>
    SearchResults = 2,

    /// <summary>Ficha de negocio.</summary>
    BusinessDetail = 3
}

/// <summary>Estado de una campaña.</summary>
public enum AdStatus
{
    /// <summary>Borrador.</summary>
    Draft = 1,

    /// <summary>Activa.</summary>
    Active = 2,

    /// <summary>En pausa.</summary>
    Paused = 3,

    /// <summary>Finalizada.</summary>
    Ended = 4
}

/// <summary>Campaña publicitaria.</summary>
public class AdCampaign : Entity, IAuditable
{
    /// <summary>Identificador del negocio anunciante.</summary>
    public Guid? AdvertiserBusinessId { get; set; }

    /// <summary>Nombre del anunciante.</summary>
    public string AdvertiserName { get; set; } = string.Empty;

    /// <summary>Título.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Cuerpo.</summary>
    public string? Body { get; set; }

    /// <summary>Clave de la imagen.</summary>
    public string? ImageKey { get; set; }

    /// <summary>Dirección de destino.</summary>
    public string TargetUrl { get; set; } = string.Empty;

    /// <summary>Espacio publicitario.</summary>
    public AdSlot Slot { get; set; }

    /// <summary>Código DIVIPOLA del departamento.</summary>
    public string? DepartmentCode { get; set; }

    /// <summary>Identificador de la categoría.</summary>
    public int? CategoryId { get; set; }

    /// <summary>Inicio de la vigencia (UTC).</summary>
    public DateTime StartsAt { get; set; }

    /// <summary>Fin de la vigencia (UTC).</summary>
    public DateTime EndsAt { get; set; }

    /// <summary>Estado.</summary>
    public AdStatus Status { get; set; } = AdStatus.Draft;

    /// <summary>Impresiones.</summary>
    public long Impressions { get; set; }

    /// <summary>Clics.</summary>
    public long Clicks { get; set; }

    /// <summary>Precio en pesos colombianos.</summary>
    public long? PriceCop { get; set; }

    /// <summary>Identificador de la orden.</summary>
    public Guid? OrderId { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTime UpdatedAt { get; set; }

    /// <summary>Negocio anunciante.</summary>
    public Business? AdvertiserBusiness { get; set; }

    /// <summary>Categoría.</summary>
    public Category? Category { get; set; }

    /// <summary>Orden de cobro.</summary>
    public BillingOrder? Order { get; set; }
}

/// <summary>Concepto de una orden de cobro.</summary>
public enum OrderKind
{
    /// <summary>Suscripción.</summary>
    Subscription = 1,

    /// <summary>Destacado.</summary>
    Featured = 2,

    /// <summary>Publicidad.</summary>
    Advertising = 3
}

/// <summary>Estado de una orden de cobro.</summary>
public enum OrderStatus
{
    /// <summary>Pendiente de pago.</summary>
    Pending = 1,

    /// <summary>Pagada.</summary>
    Paid = 2,

    /// <summary>Anulada.</summary>
    Cancelled = 3
}

/// <summary>Medio de pago.</summary>
public enum PaymentMethod
{
    /// <summary>Transferencia o consignación.</summary>
    BankTransfer = 1,

    /// <summary>Efectivo.</summary>
    Cash = 2,

    /// <summary>Otro medio.</summary>
    Other = 3
}

/// <summary>Orden de cobro.</summary>
public class BillingOrder : Entity
{
    /// <summary>Versión de la fila (xmin de PostgreSQL): una orden no se confirma ni se cancela dos veces en paralelo.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Número.</summary>
    public long Number { get; set; }

    /// <summary>Identificador del usuario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Identificador del negocio.</summary>
    public Guid? BusinessId { get; set; }

    /// <summary>Tipo.</summary>
    public OrderKind Kind { get; set; }

    /// <summary>Descripción.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Valor en pesos colombianos.</summary>
    public long AmountCop { get; set; }

    /// <summary>Estado.</summary>
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    /// <summary>Medio de pago.</summary>
    public PaymentMethod? PaymentMethod { get; set; }

    /// <summary>Referencia del pago.</summary>
    public string? PaymentReference { get; set; }

    /// <summary>Momento del pago (UTC).</summary>
    public DateTime? PaidAt { get; set; }

    /// <summary>Identificador de quien confirmó.</summary>
    public Guid? ConfirmedById { get; set; }

    /// <summary>Notas.</summary>
    public string? Notes { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Negocio.</summary>
    public Business? Business { get; set; }

    /// <summary>Número para mostrar.</summary>
    public string DisplayNumber => FormatNumber(Number);

    /// <summary>Construye el número visible de la orden.</summary>
    /// <param name="number">Número.</param>
    /// <returns>El texto resultante.</returns>
    public static string FormatNumber(long number) => $"ORD-{number:D6}";
}
