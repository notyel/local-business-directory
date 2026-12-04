using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using NetTopologySuite.Geometries;

namespace LocalBusinessDirectory.Application.Businesses;

/// <summary>Datos del formulario de negocio.</summary>
public sealed class BusinessInput
{
    /// <summary>Comercio o lugar de interés. Solo los administradores registran lugares; no cambia después de crear la ficha.</summary>
    [Display(Name = "Tipo de ficha")]
    public ListingKind Kind { get; set; } = ListingKind.Business;

    /// <summary>Datos editoriales cuando la ficha es un lugar de interés.</summary>
    public PlaceInput Place { get; set; } = new();

    /// <summary>Nombre.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaElNombre))]
    [StringLength(120, MinimumLength = 2, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ElNombreDebeTenerEntre2Y120))]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Descripción corta.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaUnaDescripcionCorta))]
    [StringLength(200, MinimumLength = 20, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LaDescripcionCortaDebeTenerEntre20Y))]
    [Display(Name = "Descripción corta")]
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    [StringLength(4000, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LaDescripcionNoPuedeSuperar4000Caracteres))]
    [Display(Name = "Descripción detallada")]
    public string? Description { get; set; }

    /// <summary>Identificador de la categoría principal.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.SeleccionaLaCategoriaPrincipal))]
    [Display(Name = "Categoría principal")]
    public int? PrimaryCategoryId { get; set; }

    /// <summary>Identificadores de las categorías secundarias.</summary>
    [Display(Name = "Categorías secundarias")]
    public List<int> SecondaryCategoryIds { get; set; } = [];

    /// <summary>Código DIVIPOLA del departamento.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.SeleccionaElDepartamento))]
    [Display(Name = "Departamento")]
    public string? DepartmentCode { get; set; }

    /// <summary>Código DIVIPOLA del municipio.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.SeleccionaElMunicipio))]
    [Display(Name = "Municipio")]
    public string? MunicipalityCode { get; set; }

    /// <summary>Dirección.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaLaDireccion))]
    [StringLength(200, MinimumLength = 5, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LaDireccionDebeTenerEntre5Y200))]
    [Display(Name = "Dirección")]
    public string Address { get; set; } = string.Empty;

    /// <summary>Barrio.</summary>
    [StringLength(100)]
    [Display(Name = "Barrio")]
    public string? Neighborhood { get; set; }

    /// <summary>Latitud.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IndicaLaUbicacionEnElMapaOEscribe))]
    [Range(-90, 90, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LatitudInvalida))]
    [Display(Name = "Latitud")]
    public double? Latitude { get; set; }

    /// <summary>Longitud.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IndicaLaUbicacionEnElMapaOEscribe))]
    [Range(-180, 180, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LongitudInvalida))]
    [Display(Name = "Longitud")]
    public double? Longitude { get; set; }

    /// <summary>Teléfono.</summary>
    [StringLength(20)]
    [Display(Name = "Teléfono")]
    public string? Phone { get; set; }

    /// <summary>Número de WhatsApp.</summary>
    [StringLength(20)]
    [Display(Name = "WhatsApp")]
    public string? WhatsApp { get; set; }

    /// <summary>Correo electrónico.</summary>
    [EmailAddress(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.CorreoInvalido))]
    [StringLength(254)]
    [Display(Name = "Correo de contacto")]
    public string? Email { get; set; }

    /// <summary>Sitio web.</summary>
    [StringLength(300)]
    [Display(Name = "Sitio web")]
    public string? Website { get; set; }

    /// <summary>Página de Facebook.</summary>
    [StringLength(300)]
    [Display(Name = "Facebook")]
    public string? FacebookUrl { get; set; }

    /// <summary>Perfil de Instagram.</summary>
    [StringLength(300)]
    [Display(Name = "Instagram")]
    public string? InstagramUrl { get; set; }

    /// <summary>Perfil de TikTok.</summary>
    [StringLength(300)]
    [Display(Name = "TikTok")]
    public string? TikTokUrl { get; set; }

    /// <summary>Perfil de X.</summary>
    [StringLength(300)]
    [Display(Name = "X (Twitter)")]
    public string? XUrl { get; set; }

    /// <summary>Canal de YouTube.</summary>
    [StringLength(300)]
    [Display(Name = "YouTube")]
    public string? YouTubeUrl { get; set; }
}

/// <summary>Resultado del registro de un negocio.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Status">Estado.</param>
public sealed record BusinessRegistrationResult(Guid Id, string Slug, BusinessStatus Status);

/// <summary>Fila del listado de negocios del usuario.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Status">Estado.</param>
/// <param name="StatusReason">Motivo del estado.</param>
/// <param name="MunicipalityName">Nombre del municipio.</param>
/// <param name="CategoryName">Nombre de la categoría.</param>
/// <param name="RatingAverage">Calificación promedio.</param>
/// <param name="ReviewCount">Total de reseñas.</param>
/// <param name="IsVerified">Si está verificado.</param>
/// <param name="LogoKey">Clave del logo.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
public sealed record OwnedBusinessRow(Guid Id, string Name, string Slug, BusinessStatus Status, string? StatusReason, string MunicipalityName, string CategoryName, decimal RatingAverage, int ReviewCount, bool IsVerified, string? LogoKey, DateTime CreatedAt);

/// <summary>Datos de un negocio para editarlo.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Status">Estado.</param>
/// <param name="StatusReason">Motivo del estado.</param>
/// <param name="Input">Datos del formulario.</param>
public sealed record BusinessEditDto(Guid Id, string Slug, BusinessStatus Status, string? StatusReason, BusinessInput Input)
{
    /// <summary>Si es un lugar de interés.</summary>
    public bool IsPlace => Input.Kind == ListingKind.Place;
}

/// <summary>Datos de un intervalo de atención.</summary>
public sealed class HourIntervalInput
{
    /// <summary>Día.</summary>
    public DayOfWeek Day { get; set; }

    /// <summary>Hora de apertura.</summary>
    public TimeOnly? OpensAt { get; set; }

    /// <summary>Hora de cierre.</summary>
    public TimeOnly? ClosesAt { get; set; }
}

/// <summary>Datos de una excepción de horario.</summary>
public sealed class HourExceptionInput
{
    /// <summary>Fecha.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.SeleccionaLaFecha))]
    [Display(Name = "Fecha")]
    public DateOnly? Date { get; set; }

    /// <summary>Si está cerrado todo el día.</summary>
    [Display(Name = "Cerrado todo el día")]
    public bool IsClosed { get; set; } = true;

    /// <summary>Hora de apertura.</summary>
    [Display(Name = "Abre")]
    public TimeOnly? OpensAt { get; set; }

    /// <summary>Hora de cierre.</summary>
    [Display(Name = "Cierra")]
    public TimeOnly? ClosesAt { get; set; }

    /// <summary>Nota.</summary>
    [StringLength(120)]
    [Display(Name = "Nota")]
    public string? Note { get; set; }
}

/// <summary>Excepción de horario para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Date">Fecha.</param>
/// <param name="IsClosed">Si está cerrado todo el día.</param>
/// <param name="OpensAt">Hora de apertura.</param>
/// <param name="ClosesAt">Hora de cierre.</param>
/// <param name="Note">Nota.</param>
public sealed record HourExceptionDto(Guid Id, DateOnly Date, bool IsClosed, TimeOnly? OpensAt, TimeOnly? ClosesAt, string? Note);

/// <summary>Horario de un negocio para editarlo.</summary>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Weekly">Horario semanal.</param>
/// <param name="Exceptions">Excepciones de horario.</param>
public sealed record ScheduleDto(Guid BusinessId, string BusinessName, string Slug, IReadOnlyList<HourInterval> Weekly, IReadOnlyList<HourExceptionDto> Exceptions);

/// <summary>Datos del formulario de producto o servicio.</summary>
public sealed class ServiceInput
{
    /// <summary>Nombre.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaElNombreDelServicioOProducto))]
    [StringLength(100, MinimumLength = 2, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ElNombreDebeTenerEntre2Y100))]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    [StringLength(500)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    /// <summary>Precio desde.</summary>
    [Range(0, 1_000_000_000, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.PrecioInvalido))]
    [Display(Name = "Precio desde (COP)")]
    public long? PriceFrom { get; set; }

    /// <summary>Posición en el orden.</summary>
    [Range(0, 1000)]
    [Display(Name = "Orden")]
    public int SortOrder { get; set; }

    /// <summary>Identificador de la categoría.</summary>
    [Display(Name = "Categoría")]
    public Guid? CategoryId { get; set; }
}

/// <summary>Producto o servicio para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Description">Descripción.</param>
/// <param name="PriceFrom">Precio desde.</param>
/// <param name="SortOrder">Posición en el orden.</param>
public sealed record ServiceDto(Guid Id, string Name, string? Description, long? PriceFrom, int SortOrder)
{
    /// <summary>Categoría del menú; null si no tiene o si el plan vigente no muestra categorías.</summary>
    public Guid? CategoryId { get; init; }

    /// <summary>Fotos del producto. En la ficha pública ya vienen recortadas al máximo del plan vigente.</summary>
    public IReadOnlyList<ServiceImageDto> Images { get; init; } = [];
}

/// <summary>Foto de un producto o servicio; <see cref="Url"/> es la URL pública (o la clave de almacenamiento dentro de los repositorios).</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Url">Dirección.</param>
public sealed record ServiceImageDto(Guid Id, string Url);

/// <summary>Productos y servicios de un negocio con sus límites.</summary>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Services">Productos y servicios.</param>
/// <param name="MaxServices">Máximo de productos y servicios.</param>
/// <param name="PlanName">Nombre del plan.</param>
public sealed record ServicesDto(Guid BusinessId, string BusinessName, string Slug, IReadOnlyList<ServiceDto> Services, int MaxServices, string PlanName)
{
    /// <summary>Máximo de fotos por producto.</summary>
    public int MaxProductImages { get; init; }

    /// <summary>Categorías del menú que permite el plan (0 = el plan no incluye categorías).</summary>
    public int MaxCategories { get; init; }

    /// <summary>Categorías.</summary>
    public IReadOnlyList<OfferingCategoryDto> Categories { get; init; } = [];

    /// <summary>
    /// Grupos que el dueño escribió en la descripción de varios productos ("Combos", "Snacks"…) y que pueden
    /// convertirse en categorías de un clic. Solo se calculan cuando el negocio aún no tiene categorías.
    /// </summary>
    public IReadOnlyList<string> SuggestedCategories { get; init; } = [];

    /// <summary>Si el plan incluye categorías de productos.</summary>
    public bool CategoriesEnabled => MaxCategories > 0;
}

/// <summary>Categoría de productos para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nombre.</param>
/// <param name="SortOrder">Posición en el orden.</param>
/// <param name="ServiceCount">Total de productos y servicios.</param>
public sealed record OfferingCategoryDto(Guid Id, string Name, int SortOrder, int ServiceCount);

/// <summary>Una sección del menú público: una categoría (o "sin categoría", con <see cref="Id"/> null) y sus productos en orden.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Anchor">Ancla dentro de la página.</param>
/// <param name="Items">Elementos.</param>
public sealed record MenuSection(Guid? Id, string Name, string Anchor, IReadOnlyList<ServiceDto> Items);

/// <summary>Persistencia de negocios.</summary>
public interface IBusinessRepository : IRepository<Business>
{
    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Business?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Busca un negocio con su horario.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Business?> FindWithScheduleAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Busca un negocio con sus productos y servicios.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Business?> FindWithServicesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Busca un negocio con sus imágenes.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Business?> FindWithImagesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Busca un negocio por su slug.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Business?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Indica si el slug está en uso.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> SlugInUseAsync(string slug, Guid? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Guarda un slug anterior.</summary>
    /// <param name="history">Slug anterior.</param>
    void AddSlugHistory(BusinessSlugHistory history);

    /// <summary>Quita un slug del historial.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task RemoveSlugHistoryAsync(string slug, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Slug actual a partir de uno anterior.</summary>
    /// <param name="oldSlug">Slug anterior.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<string?> FindCurrentSlugByHistoryAsync(string oldSlug, CancellationToken cancellationToken = default);

    /// <summary>Indica si hay un negocio parecido cerca.</summary>
    /// <param name="normalizedName">Nombre normalizado.</param>
    /// <param name="location">Ubicación.</param>
    /// <param name="meters">Metros.</param>
    /// <param name="phones">Teléfonos.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> HasPossibleDuplicateAsync(string normalizedName, Point location, double meters, IReadOnlyCollection<string> phones, Guid? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Negocios creados por un usuario desde una fecha.</summary>
    /// <param name="ownerId">Identificador del propietario.</param>
    /// <param name="sinceUtc">Fecha inicial (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> CountCreatedByOwnerSinceAsync(Guid ownerId, DateTime sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>Negocios de un usuario.</summary>
    /// <param name="ownerId">Identificador del propietario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<OwnedBusinessRow>> ListOwnedAsync(Guid ownerId, CancellationToken cancellationToken = default);

    /// <summary>Nombres de los productos y servicios.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<string>> GetServiceNamesAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Recalcula la calificación.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task RecalculateRatingAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Recalcula el total de favoritos.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> RecalculateFavoritesAsync(Guid businessId, CancellationToken cancellationToken = default);
}
