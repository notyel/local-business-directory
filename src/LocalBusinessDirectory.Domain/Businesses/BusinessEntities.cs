using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Identity;
using NetTopologySuite.Geometries;

namespace LocalBusinessDirectory.Domain.Businesses;

/// <summary>Estado de publicación de un negocio.</summary>
public enum BusinessStatus
{
    /// <summary>Publicado.</summary>
    Published = 1,

    /// <summary>En revisión.</summary>
    UnderReview = 2,

    /// <summary>Despublicado por su propietario.</summary>
    Unpublished = 3,

    /// <summary>Suspendido por un administrador.</summary>
    Suspended = 4
}

/// <summary>Ficha del directorio: un negocio o un lugar de interés.</summary>
public class Business : Entity, IAuditable, ISoftDeletable
{
    /// <summary>Máximo de categorías secundarias.</summary>
    public const int MaxSecondaryCategories = 3;

    /// <summary>Versión de la fila (xmin de PostgreSQL): evita que dos ediciones simultáneas se pisen.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Comercio o lugar de interés. Determina la URL pública (/negocios o /lugares) y las funciones disponibles.</summary>
    public ListingKind Kind { get; set; } = ListingKind.Business;

    /// <summary>Perfil editorial, solo para <see cref="ListingKind.Place"/>.</summary>
    public PlaceProfile? Place { get; set; }

    /// <summary>Identificador del propietario.</summary>
    public Guid? OwnerId { get; set; }

    /// <summary>Propietario.</summary>
    public User? Owner { get; set; }

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nombre normalizado.</summary>
    public string NormalizedName { get; set; } = string.Empty;

    /// <summary>Slug de la dirección pública.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Descripción corta.</summary>
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string? Description { get; set; }

    /// <summary>Texto adicional indexado (servicios y categorías), mantenido por los servicios.</summary>
    public string SearchKeywords { get; set; } = string.Empty;

    /// <summary>Identificador de la categoría principal.</summary>
    public int PrimaryCategoryId { get; set; }

    /// <summary>Categoría principal.</summary>
    public Category PrimaryCategory { get; set; } = null!;

    /// <summary>Categorías secundarias.</summary>
    public ICollection<BusinessCategory> SecondaryCategories { get; set; } = new List<BusinessCategory>();

    /// <summary>Código DIVIPOLA del municipio.</summary>
    public string MunicipalityCode { get; set; } = string.Empty;

    /// <summary>Municipio.</summary>
    public Municipality Municipality { get; set; } = null!;

    /// <summary>Dirección.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>Barrio.</summary>
    public string? Neighborhood { get; set; }

    /// <summary>Ubicación.</summary>
    public Point Location { get; set; } = null!;

    /// <summary>Teléfono.</summary>
    public string? Phone { get; set; }

    /// <summary>Número de WhatsApp.</summary>
    public string? WhatsApp { get; set; }

    /// <summary>Correo electrónico.</summary>
    public string? Email { get; set; }

    /// <summary>Sitio web.</summary>
    public string? Website { get; set; }

    /// <summary>Página de Facebook.</summary>
    public string? FacebookUrl { get; set; }

    /// <summary>Perfil de Instagram.</summary>
    public string? InstagramUrl { get; set; }

    /// <summary>Perfil de TikTok.</summary>
    public string? TikTokUrl { get; set; }

    /// <summary>Perfil de X.</summary>
    public string? XUrl { get; set; }

    /// <summary>Canal de YouTube.</summary>
    public string? YouTubeUrl { get; set; }

    /// <summary>Clave del logo.</summary>
    public string? LogoKey { get; set; }

    /// <summary>Clave de la portada.</summary>
    public string? CoverKey { get; set; }

    /// <summary>Plantilla elegida para mostrar la galería; si el plan ya no la incluye se muestra la básica.</summary>
    public GalleryLayout GalleryLayout { get; set; } = GalleryLayout.Grid;

    /// <summary>Estado.</summary>
    public BusinessStatus Status { get; set; } = BusinessStatus.Published;

    /// <summary>Motivo del estado.</summary>
    public string? StatusReason { get; set; }

    /// <summary>Si está verificado.</summary>
    public bool IsVerified { get; set; }

    /// <summary>Momento de la verificación (UTC).</summary>
    public DateTime? VerifiedAt { get; set; }

    /// <summary>Calificación promedio.</summary>
    public decimal RatingAverage { get; set; }

    /// <summary>Total de reseñas.</summary>
    public int ReviewCount { get; set; }

    /// <summary>Veces guardado como favorito.</summary>
    public int FavoriteCount { get; set; }

    /// <summary>Momento de publicación (UTC).</summary>
    public DateTime? PublishedAt { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTime UpdatedAt { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    /// <inheritdoc />
    public DateTime? DeletedAt { get; set; }

    /// <summary>Horario semanal.</summary>
    public ICollection<BusinessHour> Hours { get; set; } = new List<BusinessHour>();

    /// <summary>Excepciones de horario.</summary>
    public ICollection<BusinessHourException> HourExceptions { get; set; } = new List<BusinessHourException>();

    /// <summary>Productos y servicios.</summary>
    public ICollection<BusinessOffering> Services { get; set; } = new List<BusinessOffering>();

    /// <summary>Categorías de productos.</summary>
    public ICollection<OfferingCategory> OfferingCategories { get; set; } = new List<OfferingCategory>();

    /// <summary>Imágenes.</summary>
    public ICollection<BusinessImage> Images { get; set; } = new List<BusinessImage>();

    /// <summary>Latitud.</summary>
    public double Latitude => Location.Y;

    /// <summary>Longitud.</summary>
    public double Longitude => Location.X;

    /// <summary>Indica si el usuario es el propietario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public bool IsOwnedBy(Guid userId) => OwnerId == userId;

    /// <summary>Si es un lugar de interés.</summary>
    public bool IsPlace => Kind == ListingKind.Place;

    /// <summary>Ruta pública canónica según el tipo de ficha.</summary>
    /// <param name="kind">Tipo.</param>
    /// <param name="slug">Slug.</param>
    /// <returns>El texto resultante.</returns>
    public static string PublicPath(ListingKind kind, string slug) => kind == ListingKind.Place ? $"/lugares/{slug}" : $"/negocios/{slug}";

    /// <summary>Publica el negocio.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    public void Publish(DateTime utcNow)
    {
        Status = BusinessStatus.Published;
        StatusReason = null;
        PublishedAt ??= utcNow;
    }
}

/// <summary>Categoría secundaria de un negocio.</summary>
public class BusinessCategory
{
    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Identificador de la categoría.</summary>
    public int CategoryId { get; set; }

    /// <summary>Categoría.</summary>
    public Category Category { get; set; } = null!;
}

/// <summary>Slug anterior de un negocio, para redirigir.</summary>
public class BusinessSlugHistory
{
    /// <summary>Slug anterior.</summary>
    public string OldSlug { get; set; } = string.Empty;

    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>Intervalo semanal de atención de un negocio.</summary>
public class BusinessHour : Entity
{
    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Día.</summary>
    public DayOfWeek Day { get; set; }

    /// <summary>Hora de apertura.</summary>
    public TimeOnly OpensAt { get; set; }

    /// <summary>Hora de cierre.</summary>
    public TimeOnly ClosesAt { get; set; }
}

/// <summary>Excepción de horario en una fecha concreta.</summary>
public class BusinessHourException : Entity
{
    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Fecha.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Si está cerrado todo el día.</summary>
    public bool IsClosed { get; set; }

    /// <summary>Hora de apertura.</summary>
    public TimeOnly? OpensAt { get; set; }

    /// <summary>Hora de cierre.</summary>
    public TimeOnly? ClosesAt { get; set; }

    /// <summary>Nota.</summary>
    public string? Note { get; set; }
}

/// <summary>Producto o servicio de un negocio.</summary>
public class BusinessOffering : Entity
{
    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string? Description { get; set; }

    /// <summary>Precio desde.</summary>
    public long? PriceFrom { get; set; }

    /// <summary>Posición en el orden.</summary>
    public int SortOrder { get; set; }

    /// <summary>Categoría del menú del negocio (beneficio de los planes de pago); null = sin categoría.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Imágenes.</summary>
    public ICollection<OfferingImage> Images { get; set; } = new List<OfferingImage>();
}

/// <summary>
/// Categoría propia del menú de un negocio ("Combos", "Bebidas calientes"…) para agrupar sus productos y servicios.
/// Crearlas y mostrarlas es un beneficio de plan; si el plan deja de incluirlas se conservan pero no se muestran.
/// </summary>
public class OfferingCategory : Entity
{
    /// <summary>Longitud máxima del nombre.</summary>
    public const int NameMaxLength = 40;

    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Posición en el orden.</summary>
    public int SortOrder { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>Foto de un producto o servicio. Cuántas se muestran depende del plan del negocio.</summary>
public class OfferingImage : Entity
{
    /// <summary>Identificador del producto o servicio.</summary>
    public Guid OfferingId { get; set; }

    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Clave del archivo.</summary>
    public string StorageKey { get; set; } = string.Empty;

    /// <summary>Tipo de contenido.</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Tamaño en bytes.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Posición en el orden.</summary>
    public int SortOrder { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Plantillas de galería, en el orden en que los planes las desbloquean:
/// Gratis usa la primera, Profesional las dos primeras y Premium las cuatro.
/// </summary>
public enum GalleryLayout
{
    /// <summary>Cuadrícula.</summary>
    Grid = 1,

    /// <summary>Mosaico.</summary>
    Mosaic = 2,

    /// <summary>Carrusel.</summary>
    Carousel = 3,

    /// <summary>Escenario.</summary>
    Spotlight = 4
}

/// <summary>Plantillas de galería disponibles.</summary>
public static class GalleryLayouts
{
    /// <summary>Todos los valores.</summary>
    public static readonly GalleryLayout[] All = [GalleryLayout.Grid, GalleryLayout.Mosaic, GalleryLayout.Carousel, GalleryLayout.Spotlight];

    /// <summary>Plantillas disponibles según el plan.</summary>
    /// <param name="count">Cantidad.</param>
    /// <returns>Los elementos encontrados.</returns>
    public static IReadOnlyList<GalleryLayout> Available(int count) => All.Take(Math.Clamp(count, 1, All.Length)).ToList();

    /// <summary>La plantilla elegida si el plan la incluye; si no, la básica.</summary>
    /// <param name="chosen">Plantilla elegida.</param>
    /// <param name="count">Cantidad.</param>
    /// <returns>Los datos solicitados (<see cref="GalleryLayout"/>).</returns>
    public static GalleryLayout Effective(GalleryLayout chosen, int count) => Available(count).Contains(chosen) ? chosen : GalleryLayout.Grid;

    /// <summary>Nombre de la plantilla.</summary>
    /// <param name="layout">Plantilla.</param>
    /// <returns>El texto resultante.</returns>
    public static string Name(GalleryLayout layout) => layout switch
    {
        GalleryLayout.Mosaic => "Editorial",
        GalleryLayout.Carousel => "Cinemática",
        GalleryLayout.Spotlight => "Portada",
        _ => "Esencial"
    };

    /// <summary>Descripción de la plantilla.</summary>
    /// <param name="layout">Plantilla.</param>
    /// <returns>El texto resultante.</returns>
    public static string Description(GalleryLayout layout) => layout switch
    {
        GalleryLayout.Mosaic => "Una foto protagonista y el resto en composición de revista.",
        GalleryLayout.Carousel => "Carrusel a lo ancho, con barra de avance y la siguiente foto asomándose.",
        GalleryLayout.Spotlight => "Escenario oscuro, foto grande con su nombre y tira de miniaturas.",
        _ => "Cuadrícula pareja, limpia y rápida de recorrer."
    };
}

/// <summary>
/// Galería de los lugares de interés: son fichas editoriales sin plan, así que tienen un cupo propio
/// y todas las plantillas disponibles.
/// </summary>
public static class PlaceGallery
{
    /// <summary>Máximo de fotos.</summary>
    public const int MaxPhotos = 30;

    /// <summary>Nombre del plan.</summary>
    public const string PlanName = "Lugar de interés";
}

/// <summary>Tipo de imagen de un negocio.</summary>
public enum ImageKind
{
    /// <summary>Logo.</summary>
    Logo = 1,

    /// <summary>Portada.</summary>
    Cover = 2,

    /// <summary>Galería.</summary>
    Gallery = 3
}

/// <summary>Imagen de un negocio.</summary>
public class BusinessImage : Entity
{
    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Tipo.</summary>
    public ImageKind Kind { get; set; }

    /// <summary>Clave del archivo.</summary>
    public string StorageKey { get; set; } = string.Empty;

    /// <summary>Tipo de contenido.</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Tamaño en bytes.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Leyenda.</summary>
    public string? Caption { get; set; }

    /// <summary>Autoría y licencia de una foto de terceros ("Autor · CC BY-SA 4.0 · Wikimedia Commons").</summary>
    public string? Credit { get; set; }

    /// <summary>Página de origen de una foto de terceros (enlace de atribución que exige la licencia).</summary>
    public string? SourceUrl { get; set; }

    /// <summary>Posición en el orden.</summary>
    public int SortOrder { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Longitud máxima del crédito.</summary>
    public const int MaxCreditLength = 300;

    /// <summary>Longitud máxima de la dirección de origen.</summary>
    public const int MaxSourceUrlLength = 500;
}
