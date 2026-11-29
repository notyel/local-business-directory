using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.Application.Directory;

public enum SearchSort
{
    Relevance = 0,
    Rating = 1,
    Reviews = 2,
    Newest = 3,
    Name = 4,
    Distance = 5
}

/// <summary>Parámetros de búsqueda tal como llegan de la petición (se normalizan en el servicio).</summary>
public sealed class SearchCriteria
{
    public string? Query { get; set; }
    public string? Category { get; set; }
    public string? Department { get; set; }
    public string? Municipality { get; set; }
    public bool OpenNow { get; set; }
    public bool VerifiedOnly { get; set; }
    public int? MinRating { get; set; }

    /// <summary>Restringe a comercios o a lugares de interés; nulo = ambos.</summary>
    public ListingKind? Kind { get; set; }
    public SearchSort Sort { get; set; } = SearchSort.Relevance;
    public double? Lat { get; set; }
    public double? Lng { get; set; }
    public double? RadiusKm { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed record SearchQuery(
    string? Text,
    IReadOnlyList<int>? CategoryIds,
    string? DepartmentCode,
    string? MunicipalityCode,
    bool OpenNow,
    bool VerifiedOnly,
    int? MinRating,
    SearchSort Sort,
    double? Latitude,
    double? Longitude,
    double? RadiusMeters,
    IReadOnlyCollection<Guid> ExcludeIds,
    int Page,
    int PageSize,
    DateTime UtcNow,
    DateOnly LocalDate,
    TimeOnly LocalTime,
    DayOfWeek LocalDay,
    ListingKind? Kind = null)
{
    public bool HasGeo => Latitude is not null && Longitude is not null && RadiusMeters is not null;
}

/// <summary>Ámbitos de destacados que aplican a una búsqueda.</summary>
public sealed record FeaturedScopeFilter(string? MunicipalityCode, string? DepartmentCode);

public sealed record BusinessCardData(
    Guid Id, string Slug, string Name, string ShortDescription, string CategoryName, string MunicipalityName, string DepartmentName,
    string Address, double Latitude, double Longitude, decimal RatingAverage, int ReviewCount, bool IsVerified,
    string? LogoKey, string? CoverKey, double? DistanceMeters, ListingKind Kind = ListingKind.Business, PlaceType? PlaceType = null,
    CardExtras? Extras = null);

/// <summary>Reseña que se cita en la tarjeta: la mejor valorada y más reciente.</summary>
public sealed record CardReview(string Comment, string AuthorName, int Rating, DateTime CreatedAt);

/// <summary>Datos de decisión de la tarjeta, cargados en lote para una página de resultados.</summary>
public sealed record CardExtras(
    string? Neighborhood, string? Phone, string? WhatsApp, DateTime? PublishedAt,
    IReadOnlyList<string> GalleryKeys, CardReview? TopReview, IReadOnlyList<string> Highlights, long? PriceFrom,
    string? Admission, string? SuggestedDuration)
{
    public static readonly CardExtras Empty = new(null, null, null, null, [], null, [], null, null, null);
}

public sealed record BusinessCardDto(
    Guid Id, string Slug, string Name, string ShortDescription, string CategoryName, string MunicipalityName, string DepartmentName,
    string Address, double Latitude, double Longitude, decimal RatingAverage, int ReviewCount, bool IsVerified,
    string? LogoUrl, string? CoverUrl, double? DistanceMeters, OpenState OpenState, bool IsFeatured,
    ListingKind Kind = ListingKind.Business, PlaceType? PlaceType = null)
{
    /// <summary>Máximo de fotos de la galería de la tarjeta (portada incluida).</summary>
    public const int MaxCardPhotos = 6;

    /// <summary>Días desde la publicación en los que se muestra «Nuevo en Nayuba».</summary>
    public const int NewForDays = 30;

    /// <summary>Portada seguida de las primeras fotos de la galería, sin repetir.</summary>
    public IReadOnlyList<string> PhotoUrls { get; init; } = [];

    public OpenChange? NextChange { get; init; }
    public CardExtras Extras { get; init; } = CardExtras.Empty;
    public bool IsNew { get; init; }

    public bool IsPlace => Kind == ListingKind.Place;

    /// <summary>URL pública según el tipo de ficha (/negocios o /lugares).</summary>
    public string Url => Business.PublicPath(Kind, Slug);
}

public sealed record ScheduleData(IReadOnlyList<HourInterval> Weekly, IReadOnlyList<HourExceptionRule> Exceptions);

public sealed record SearchResultDto(
    PagedResult<BusinessCardDto> Results,
    IReadOnlyList<BusinessCardDto> Featured,
    CategoryDto? Category,
    DepartmentDto? Department,
    MunicipalityDto? Municipality,
    double? RadiusKm,
    bool GeoIgnored,
    SearchCriteria Criteria);

public sealed record HomeDto(
    IReadOnlyList<CategoryDto> Categories,
    IReadOnlyDictionary<int, int> CategoryCounts,
    IReadOnlyList<BusinessCardDto> Featured,
    IReadOnlyList<BusinessCardDto> TopRated,
    IReadOnlyList<BusinessCardDto> Newest,
    int PublishedCount,
    IReadOnlyList<BusinessCardDto> Places);

/// <summary>Recomendaciones locales de la página de inicio para la ciudad del visitante.</summary>
public sealed record LocalPicksDto(
    string MunicipalityCode,
    string CityName,
    string AreaName,
    bool IsDepartmentFallback,
    IReadOnlyList<BusinessCardDto> TopRated,
    IReadOnlyList<BusinessCardDto> OpenNow,
    IReadOnlyList<BusinessCardDto> Places)
{
    public bool IsEmpty => TopRated.Count == 0 && OpenNow.Count == 0 && Places.Count == 0;
}

/// <summary>Negocios y lugares alrededor de una ficha, con los horarios resueltos en una sola consulta.</summary>
public sealed record NearbyGroupsDto(IReadOnlyList<BusinessCardDto> Businesses, IReadOnlyList<BusinessCardDto> Places);

public sealed record DetailCategory(int Id, string Name, string Slug);

public sealed record BusinessDetailData(
    Guid Id, Guid? OwnerId, string Name, string Slug, string ShortDescription, string? Description, BusinessStatus Status, string? StatusReason,
    bool IsVerified, DetailCategory PrimaryCategory, IReadOnlyList<DetailCategory> SecondaryCategories,
    string MunicipalityCode, string MunicipalityName, string MunicipalitySlug, string DepartmentCode, string DepartmentName, string DepartmentSlug,
    string Address, string? Neighborhood, double Latitude, double Longitude,
    string? Phone, string? WhatsApp, string? Email, string? Website,
    string? FacebookUrl, string? InstagramUrl, string? TikTokUrl, string? XUrl, string? YouTubeUrl,
    string? LogoKey, string? CoverKey, decimal RatingAverage, int ReviewCount, int FavoriteCount, DateTime UpdatedAt,
    IReadOnlyList<HourInterval> Hours, IReadOnlyList<HourExceptionRule> Exceptions,
    IReadOnlyList<ServiceDto> Services, IReadOnlyList<GalleryPhoto> Gallery,
    ListingKind Kind = ListingKind.Business, PlaceProfile? Place = null)
{
    public bool IsPlace => Kind == ListingKind.Place;
    public string Url => Business.PublicPath(Kind, Slug);

    /// <summary>Plantilla de galería elegida por el negocio (sin validar contra el plan).</summary>
    public GalleryLayout GalleryLayout { get; init; } = GalleryLayout.Grid;

    /// <summary>Categorías del menú del negocio, en orden (sin validar contra el plan).</summary>
    public IReadOnlyList<(Guid Id, string Name)> ServiceCategories { get; init; } = [];
}

/// <summary>
/// Foto de la galería pública. En <see cref="BusinessDetailData"/> <see cref="Url"/> lleva la clave de almacenamiento;
/// el servicio la convierte en URL pública. <see cref="Credit"/> y <see cref="SourceUrl"/> son la atribución de las
/// fotos de terceros (bancos con licencia libre).
/// </summary>
public sealed record GalleryPhoto(string Url, string? Caption, string? Credit = null, string? SourceUrl = null);

public sealed record BusinessDetailDto(
    BusinessDetailData Data,
    string? LogoUrl,
    string? CoverUrl,
    IReadOnlyList<GalleryPhoto> Gallery,
    OpenState OpenState,
    IReadOnlyList<HourExceptionRule> UpcomingExceptions,
    bool IsOwner,
    bool CanManage,
    bool IsPubliclyVisible)
{
    /// <summary>Plantilla de galería que permite el plan vigente.</summary>
    public GalleryLayout GalleryLayout { get; init; } = GalleryLayout.Grid;

    /// <summary>Los clientes pueden subir fotos con su reseña y las fotos de reseñas se muestran (plan de pago activo o lugar de interés).</summary>
    public bool ReviewPhotosEnabled { get; init; }

    /// <summary>Beneficio de visibilidad en buscadores: datos estructurados completos y prioridad en el sitemap.</summary>
    public bool SearchEngineVisibility { get; init; }

    /// <summary>Nombre del plan vigente, para invitar al dueño a mejorar.</summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>Productos agrupados en secciones de menú; una sola sección si el plan no incluye categorías.</summary>
    public IReadOnlyList<MenuSection> Menu { get; init; } = [];

    /// <summary>El menú está organizado en categorías del negocio (más de una sección con nombre propio).</summary>
    public bool HasMenuCategories => Menu.Count > 1 || Menu.Any(s => s.Id is not null);
}

/// <summary>Resultado de buscar una ficha: el detalle, o la ruta pública vigente si el slug cambió.</summary>
public sealed record DetailLookup(BusinessDetailDto? Detail, string? RedirectPath);

public interface IDirectoryRepository
{
    Task<PagedResult<BusinessCardData>> SearchAsync(SearchQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusinessCardData>> GetFeaturedAsync(SearchQuery filters, FeaturedScopeFilter scope, int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, ScheduleData>> GetSchedulesAsync(IReadOnlyCollection<Guid> businessIds, DateOnly fromDate, CancellationToken cancellationToken = default);
    Task<BusinessDetailData?> GetDetailAsync(string slug, CancellationToken cancellationToken = default);
    /// <summary>Ruta pública vigente (/negocios/… o /lugares/…) de una ficha a partir de un slug antiguo.</summary>
    Task<string?> FindRedirectPathAsync(string oldSlug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusinessCardData>> GetNearbyAsync(double latitude, double longitude, Guid excludeId, ListingKind? kind, double radiusMeters, int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusinessCardData>> GetCardsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
    Task<int> CountPublishedAsync(CancellationToken cancellationToken = default);
}
