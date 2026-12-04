using LocalBusinessDirectory.Application.Common.Validation;
using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Monetization;

namespace LocalBusinessDirectory.Application.Monetization;

/// <summary>Límites y beneficios de un plan.</summary>
/// <param name="PlanId">Identificador del plan.</param>
/// <param name="PlanCode">Código del plan.</param>
/// <param name="PlanName">Nombre del plan.</param>
/// <param name="MaxGalleryPhotos">Máximo de fotos en la galería.</param>
/// <param name="MaxServices">Máximo de productos y servicios.</param>
/// <param name="IncludesAnalytics">Si incluye estadísticas avanzadas.</param>
/// <param name="SearchBoost">Impulso en los resultados.</param>
/// <param name="EndsAt">Fin de la vigencia (UTC).</param>
public sealed record PlanLimits(int PlanId, string PlanCode, string PlanName, int MaxGalleryPhotos, int MaxServices, bool IncludesAnalytics, int SearchBoost, DateTime? EndsAt)
{
    /// <summary>Máximo de fotos por producto.</summary>
    public int MaxProductImages { get; init; }

    /// <summary>Si se admiten fotos en las reseñas.</summary>
    public bool AllowsReviewPhotos { get; init; }

    /// <summary>Cantidad de plantillas de galería disponibles.</summary>
    public int GalleryLayouts { get; init; } = 1;

    /// <summary>Si se indexa en buscadores.</summary>
    public bool SearchEngineVisibility { get; init; }

    /// <summary>Máximo de categorías de productos.</summary>
    public int MaxProductCategories { get; init; }

    /// <summary>Plan de pago vigente (con fecha de vencimiento): el plan gratuito no tiene <see cref="EndsAt"/>.</summary>
    public bool IsPaid => EndsAt is not null;

    /// <summary>
    /// Límites de galería según el tipo de ficha: los lugares de interés no tienen plan, así que reciben
    /// el cupo editorial (<see cref="PlaceGallery"/>) y todas las plantillas.
    /// </summary>
    /// <param name="kind">Tipo.</param>
    /// <returns>Los datos solicitados (<see cref="PlanLimits"/>).</returns>
    public PlanLimits ForListing(ListingKind kind) => kind == ListingKind.Place
        ? this with { PlanName = PlaceGallery.PlanName, MaxGalleryPhotos = PlaceGallery.MaxPhotos, GalleryLayouts = Domain.Businesses.GalleryLayouts.All.Length }
        : this;
}

/// <summary>Plan para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Code">Código.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Description">Descripción.</param>
/// <param name="MonthlyPriceCop">Precio mensual en pesos colombianos.</param>
/// <param name="MaxGalleryPhotos">Máximo de fotos en la galería.</param>
/// <param name="MaxServices">Máximo de productos y servicios.</param>
/// <param name="IncludesAnalytics">Si incluye estadísticas avanzadas.</param>
/// <param name="SearchBoost">Impulso en los resultados.</param>
/// <param name="IsDefault">Si es el predeterminado.</param>
/// <param name="IsActive">Si está activo.</param>
/// <param name="SortOrder">Posición en el orden.</param>
public sealed record PlanDto(int Id, string Code, string Name, string? Description, long MonthlyPriceCop, int MaxGalleryPhotos, int MaxServices, bool IncludesAnalytics, int SearchBoost, bool IsDefault, bool IsActive, int SortOrder)
{
    /// <summary>Máximo de fotos por producto.</summary>
    public int MaxProductImages { get; init; }

    /// <summary>Si se admiten fotos en las reseñas.</summary>
    public bool AllowsReviewPhotos { get; init; }

    /// <summary>Cantidad de plantillas de galería disponibles.</summary>
    public int GalleryLayouts { get; init; } = 1;

    /// <summary>Si se indexa en buscadores.</summary>
    public bool SearchEngineVisibility { get; init; }

    /// <summary>Máximo de categorías de productos.</summary>
    public int MaxProductCategories { get; init; }
}

/// <summary>Oferta de destacado para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Scope">Ámbito.</param>
/// <param name="DurationDays">Duración en días.</param>
/// <param name="PriceCop">Precio en pesos colombianos.</param>
/// <param name="IsActive">Si está activo.</param>
public sealed record FeaturedOfferDto(int Id, string Name, FeaturedScope Scope, int DurationDays, long PriceCop, bool IsActive);

/// <summary>Fila del listado de órdenes.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Number">Número.</param>
/// <param name="Kind">Tipo.</param>
/// <param name="Description">Descripción.</param>
/// <param name="AmountCop">Valor en pesos colombianos.</param>
/// <param name="Status">Estado.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="PaidAt">Momento del pago (UTC).</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="BusinessSlug">Slug del negocio.</param>
/// <param name="UserEmail">Correo del usuario.</param>
/// <param name="PaymentMethod">Medio de pago.</param>
/// <param name="PaymentReference">Referencia del pago.</param>
public sealed record OrderRow(Guid Id, string Number, OrderKind Kind, string Description, long AmountCop, OrderStatus Status, DateTime CreatedAt, DateTime? PaidAt, string? BusinessName, string? BusinessSlug, string UserEmail, PaymentMethod? PaymentMethod, string? PaymentReference);

/// <summary>Fila del listado de suscripciones.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="PlanName">Nombre del plan.</param>
/// <param name="Months">Meses.</param>
/// <param name="Status">Estado.</param>
/// <param name="StartsAt">Inicio de la vigencia (UTC).</param>
/// <param name="EndsAt">Fin de la vigencia (UTC).</param>
/// <param name="OrderNumber">Número de la orden.</param>
public sealed record SubscriptionRow(Guid Id, string PlanName, int Months, EntitlementStatus Status, DateTime? StartsAt, DateTime? EndsAt, string OrderNumber);

/// <summary>Fila del listado de destacados.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="OfferName">Nombre de la oferta.</param>
/// <param name="Scope">Ámbito.</param>
/// <param name="Status">Estado.</param>
/// <param name="StartsAt">Inicio de la vigencia (UTC).</param>
/// <param name="EndsAt">Fin de la vigencia (UTC).</param>
/// <param name="OrderNumber">Número de la orden.</param>
public sealed record FeaturedRow(Guid Id, string OfferName, FeaturedScope Scope, EntitlementStatus Status, DateTime? StartsAt, DateTime? EndsAt, string OrderNumber);

/// <summary>Plan, suscripciones y destacados de un negocio.</summary>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="CurrentPlan">Plan vigente.</param>
/// <param name="Plans">Planes.</param>
/// <param name="FeaturedOffers">Ofertas de destacado.</param>
/// <param name="Subscriptions">Suscripciones.</param>
/// <param name="Featured">Destacados.</param>
/// <param name="HasPendingSubscriptionOrder">Si hay una orden de suscripción pendiente.</param>
public sealed record BusinessBillingDto(Guid BusinessId, string BusinessName, string Slug, PlanLimits CurrentPlan, IReadOnlyList<PlanDto> Plans, IReadOnlyList<FeaturedOfferDto> FeaturedOffers, IReadOnlyList<SubscriptionRow> Subscriptions, IReadOnlyList<FeaturedRow> Featured, bool HasPendingSubscriptionOrder);

/// <summary>Datos del formulario de plan.</summary>
public sealed class PlanInput
{
    /// <summary>Código.</summary>
    [Required, StringLength(30, MinimumLength = 2), RegularExpression("^[a-z0-9-]+$", ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.UsaMinusculasNumerosYGuiones))]
    [Display(Name = "Código")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    [Required, StringLength(60, MinimumLength = 2)]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    [StringLength(300)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    /// <summary>Precio mensual en pesos colombianos.</summary>
    [Range(0, 100_000_000)]
    [Display(Name = "Precio mensual (COP)")]
    public long MonthlyPriceCop { get; set; }

    /// <summary>Máximo de fotos en la galería.</summary>
    [Range(0, 500)]
    [Display(Name = "Máximo de fotos")]
    public int MaxGalleryPhotos { get; set; }

    /// <summary>Máximo de productos y servicios.</summary>
    [Range(0, 1000)]
    [Display(Name = "Máximo de servicios")]
    public int MaxServices { get; set; }

    /// <summary>Si incluye estadísticas avanzadas.</summary>
    [Display(Name = "Incluye estadísticas avanzadas")]
    public bool IncludesAnalytics { get; set; }

    /// <summary>Impulso en los resultados.</summary>
    [Range(0, 10)]
    [Display(Name = "Impulso en búsqueda")]
    public int SearchBoost { get; set; }

    /// <summary>Máximo de fotos por producto.</summary>
    [Range(0, 10)]
    [Display(Name = "Fotos por producto o servicio")]
    public int MaxProductImages { get; set; }

    /// <summary>Si se admiten fotos en las reseñas.</summary>
    [Display(Name = "Reseñas con fotos")]
    public bool AllowsReviewPhotos { get; set; }

    /// <summary>Cantidad de plantillas de galería disponibles.</summary>
    [Range(1, 4)]
    [Display(Name = "Plantillas de galería")]
    public int GalleryLayouts { get; set; } = 1;

    /// <summary>Si se indexa en buscadores.</summary>
    [Display(Name = "Visibilidad en buscadores")]
    public bool SearchEngineVisibility { get; set; }

    /// <summary>Máximo de categorías de productos.</summary>
    [Range(0, 200)]
    [Display(Name = "Categorías de productos")]
    public int MaxProductCategories { get; set; }

    /// <summary>Si está activo.</summary>
    [Display(Name = "Activo")]
    public bool IsActive { get; set; } = true;

    /// <summary>Posición en el orden.</summary>
    [Range(0, 100)]
    [Display(Name = "Orden")]
    public int SortOrder { get; set; }
}

/// <summary>Datos del formulario de oferta de destacado.</summary>
public sealed class FeaturedOfferInput
{
    /// <summary>Nombre.</summary>
    [Required, StringLength(80, MinimumLength = 2)]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Ámbito.</summary>
    [Display(Name = "Ámbito")]
    public FeaturedScope Scope { get; set; } = FeaturedScope.Municipality;

    /// <summary>Duración en días.</summary>
    [Range(1, 365)]
    [Display(Name = "Duración (días)")]
    public int DurationDays { get; set; } = 30;

    /// <summary>Precio en pesos colombianos.</summary>
    [Range(0, 100_000_000)]
    [Display(Name = "Precio (COP)")]
    public long PriceCop { get; set; }

    /// <summary>Si está activo.</summary>
    [Display(Name = "Activa")]
    public bool IsActive { get; set; } = true;
}

/// <summary>Datos para confirmar un pago.</summary>
public sealed class ConfirmPaymentInput
{
    /// <summary>Medio de pago.</summary>
    [Display(Name = "Método de pago")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;

    /// <summary>Referencia del pago.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaLaReferenciaDelPago))]
    [StringLength(100)]
    [Display(Name = "Referencia")]
    public string PaymentReference { get; set; } = string.Empty;

    /// <summary>Notas.</summary>
    [StringLength(500)]
    [Display(Name = "Notas")]
    public string? Notes { get; set; }
}

/// <summary>Configuración de los cobros.</summary>
public sealed class BillingOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Billing";

    /// <summary>Instrucciones de pago.</summary>
    [NotEmptyOrWhitespace]
    public string PaymentInstructions { get; set; } =
        "Realiza una transferencia o consignación a la cuenta indicada por el directorio y envía el comprobante a pagos@directorio.co.";
}

/// <summary>Persistencia de planes y ofertas.</summary>
public interface IPlanRepository
{
    /// <summary>Lista los planes.</summary>
    /// <param name="activeOnly">Si solo se incluyen los activos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<SubscriptionPlan>> ListAsync(bool activeOnly, CancellationToken cancellationToken = default);

    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<SubscriptionPlan?> FindAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Plan predeterminado.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="SubscriptionPlan"/>).</returns>
    Task<SubscriptionPlan> GetDefaultAsync(CancellationToken cancellationToken = default);

    /// <summary>Indica si el código existe.</summary>
    /// <param name="code">Código.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Agrega un plan.</summary>
    /// <param name="plan">Plan.</param>
    void Add(SubscriptionPlan plan);

    /// <summary>Lista las ofertas.</summary>
    /// <param name="activeOnly">Si solo se incluyen los activos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<FeaturedOffer>> ListOffersAsync(bool activeOnly, CancellationToken cancellationToken = default);

    /// <summary>Busca una oferta.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<FeaturedOffer?> FindOfferAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Agrega una oferta.</summary>
    /// <param name="offer">Oferta.</param>
    void AddOffer(FeaturedOffer offer);
}

/// <summary>Persistencia de órdenes, suscripciones y destacados.</summary>
public interface IBillingRepository
{
    /// <summary>Agrega una orden.</summary>
    /// <param name="order">Orden.</param>
    void AddOrder(BillingOrder order);

    /// <summary>Agrega una suscripción.</summary>
    /// <param name="subscription">Suscripción.</param>
    void AddSubscription(BusinessSubscription subscription);

    /// <summary>Agrega un destacado.</summary>
    /// <param name="listing">Destacado.</param>
    void AddFeatured(FeaturedListing listing);

    /// <summary>Busca una orden.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BillingOrder?> FindOrderAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Busca la suscripción de una orden.</summary>
    /// <param name="orderId">Identificador de la orden.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BusinessSubscription?> FindSubscriptionByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Busca el destacado de una orden.</summary>
    /// <param name="orderId">Identificador de la orden.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<FeaturedListing?> FindFeaturedByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Plan vigente de un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<SubscriptionPlan?> GetCurrentPlanAsync(Guid businessId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Fin de la suscripción vigente.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<DateTime?> GetCurrentSubscriptionEndAsync(Guid businessId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Fin de la última suscripción activa.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="planId">Identificador del plan.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<DateTime?> GetLatestActiveSubscriptionEndAsync(Guid businessId, int planId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Fin del último destacado activo.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="scope">Ámbito.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<DateTime?> GetLatestActiveFeaturedEndAsync(Guid businessId, FeaturedScope scope, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Indica si hay una suscripción pendiente de pago.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> HasPendingSubscriptionAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Suscripciones de un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<SubscriptionRow>> ListSubscriptionsAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Destacados de un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<FeaturedRow>> ListFeaturedAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Órdenes de un usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<OrderRow>> ListOrdersForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Busca órdenes.</summary>
    /// <param name="status">Estado.</param>
    /// <param name="kind">Tipo.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<OrderRow>> SearchOrdersAsync(OrderStatus? status, OrderKind? kind, string? query, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Vence las suscripciones terminadas.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> ExpireSubscriptionsAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Vence los destacados terminados.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> ExpireFeaturedAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Suscripciones por vencer sin aviso.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="untilUtc">Fin del periodo (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BusinessSubscription>> ListExpiringUnnotifiedAsync(DateTime utcNow, DateTime untilUtc, CancellationToken cancellationToken = default);
}
