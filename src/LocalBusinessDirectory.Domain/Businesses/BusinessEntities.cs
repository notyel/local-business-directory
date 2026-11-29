using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Identity;
using NetTopologySuite.Geometries;

namespace LocalBusinessDirectory.Domain.Businesses;

public enum BusinessStatus
{
    Published = 1,
    UnderReview = 2,
    Unpublished = 3,
    Suspended = 4
}

public class Business : Entity, IAuditable, ISoftDeletable
{
    public const int MaxSecondaryCategories = 3;

    /// <summary>Versión de la fila (xmin de PostgreSQL): evita que dos ediciones simultáneas se pisen.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Comercio o lugar de interés. Determina la URL pública (/negocios o /lugares) y las funciones disponibles.</summary>
    public ListingKind Kind { get; set; } = ListingKind.Business;

    /// <summary>Perfil editorial, solo para <see cref="ListingKind.Place"/>.</summary>
    public PlaceProfile? Place { get; set; }

    public Guid? OwnerId { get; set; }
    public User? Owner { get; set; }

    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Texto adicional indexado (servicios y categorías), mantenido por los servicios.</summary>
    public string SearchKeywords { get; set; } = string.Empty;

    public int PrimaryCategoryId { get; set; }
    public Category PrimaryCategory { get; set; } = null!;
    public ICollection<BusinessCategory> SecondaryCategories { get; set; } = new List<BusinessCategory>();

    public string MunicipalityCode { get; set; } = string.Empty;
    public Municipality Municipality { get; set; } = null!;
    public string Address { get; set; } = string.Empty;
    public string? Neighborhood { get; set; }
    public Point Location { get; set; } = null!;

    public string? Phone { get; set; }
    public string? WhatsApp { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? TikTokUrl { get; set; }
    public string? XUrl { get; set; }
    public string? YouTubeUrl { get; set; }

    public string? LogoKey { get; set; }
    public string? CoverKey { get; set; }

    /// <summary>Plantilla elegida para mostrar la galería; si el plan ya no la incluye se muestra la básica.</summary>
    public GalleryLayout GalleryLayout { get; set; } = GalleryLayout.Grid;

    public BusinessStatus Status { get; set; } = BusinessStatus.Published;
    public string? StatusReason { get; set; }
    public bool IsVerified { get; set; }
    public DateTime? VerifiedAt { get; set; }

    public decimal RatingAverage { get; set; }
    public int ReviewCount { get; set; }
    public int FavoriteCount { get; set; }

    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<BusinessHour> Hours { get; set; } = new List<BusinessHour>();
    public ICollection<BusinessHourException> HourExceptions { get; set; } = new List<BusinessHourException>();
    public ICollection<BusinessOffering> Services { get; set; } = new List<BusinessOffering>();
    public ICollection<OfferingCategory> OfferingCategories { get; set; } = new List<OfferingCategory>();
    public ICollection<BusinessImage> Images { get; set; } = new List<BusinessImage>();

    public double Latitude => Location.Y;
    public double Longitude => Location.X;

    public bool IsOwnedBy(Guid userId) => OwnerId == userId;

    public bool IsPlace => Kind == ListingKind.Place;

    /// <summary>Ruta pública canónica según el tipo de ficha.</summary>
    public static string PublicPath(ListingKind kind, string slug) => kind == ListingKind.Place ? $"/lugares/{slug}" : $"/negocios/{slug}";

    public void Publish(DateTime utcNow)
    {
        Status = BusinessStatus.Published;
        StatusReason = null;
        PublishedAt ??= utcNow;
    }
}

public class BusinessCategory
{
    public Guid BusinessId { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}

public class BusinessSlugHistory
{
    public string OldSlug { get; set; } = string.Empty;
    public Guid BusinessId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BusinessHour : Entity
{
    public Guid BusinessId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
}

public class BusinessHourException : Entity
{
    public Guid BusinessId { get; set; }
    public DateOnly Date { get; set; }
    public bool IsClosed { get; set; }
    public TimeOnly? OpensAt { get; set; }
    public TimeOnly? ClosesAt { get; set; }
    public string? Note { get; set; }
}

public class BusinessOffering : Entity
{
    public Guid BusinessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long? PriceFrom { get; set; }
    public int SortOrder { get; set; }

    /// <summary>Categoría del menú del negocio (beneficio de los planes de pago); null = sin categoría.</summary>
    public Guid? CategoryId { get; set; }

    public ICollection<OfferingImage> Images { get; set; } = new List<OfferingImage>();
}

/// <summary>
/// Categoría propia del menú de un negocio ("Combos", "Bebidas calientes"…) para agrupar sus productos y servicios.
/// Crearlas y mostrarlas es un beneficio de plan; si el plan deja de incluirlas se conservan pero no se muestran.
/// </summary>
public class OfferingCategory : Entity
{
    public const int NameMaxLength = 40;

    public Guid BusinessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Foto de un producto o servicio. Cuántas se muestran depende del plan del negocio.</summary>
public class OfferingImage : Entity
{
    public Guid OfferingId { get; set; }
    public Guid BusinessId { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Plantillas de galería, en el orden en que los planes las desbloquean:
/// Gratis usa la primera, Profesional las dos primeras y Premium las cuatro.
/// </summary>
public enum GalleryLayout
{
    Grid = 1,
    Mosaic = 2,
    Carousel = 3,
    Spotlight = 4
}

public static class GalleryLayouts
{
    public static readonly GalleryLayout[] All = [GalleryLayout.Grid, GalleryLayout.Mosaic, GalleryLayout.Carousel, GalleryLayout.Spotlight];

    public static IReadOnlyList<GalleryLayout> Available(int count) => All.Take(Math.Clamp(count, 1, All.Length)).ToList();

    /// <summary>La plantilla elegida si el plan la incluye; si no, la básica.</summary>
    public static GalleryLayout Effective(GalleryLayout chosen, int count) => Available(count).Contains(chosen) ? chosen : GalleryLayout.Grid;

    public static string Name(GalleryLayout layout) => layout switch
    {
        GalleryLayout.Mosaic => "Editorial",
        GalleryLayout.Carousel => "Cinemática",
        GalleryLayout.Spotlight => "Portada",
        _ => "Esencial"
    };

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
    public const int MaxPhotos = 30;
    public const string PlanName = "Lugar de interés";
}

public enum ImageKind
{
    Logo = 1,
    Cover = 2,
    Gallery = 3
}

public class BusinessImage : Entity
{
    public Guid BusinessId { get; set; }
    public ImageKind Kind { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string? Caption { get; set; }

    /// <summary>Autoría y licencia de una foto de terceros ("Autor · CC BY-SA 4.0 · Wikimedia Commons").</summary>
    public string? Credit { get; set; }

    /// <summary>Página de origen de una foto de terceros (enlace de atribución que exige la licencia).</summary>
    public string? SourceUrl { get; set; }

    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }

    public const int MaxCreditLength = 300;
    public const int MaxSourceUrlLength = 500;
}
