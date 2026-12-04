using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.Application.Directory;

/// <summary>Orden de los resultados.</summary>
public enum SearchSort
{
    /// <summary>Más relevantes primero.</summary>
    Relevance = 0,

    /// <summary>Mejor calificados primero.</summary>
    Rating = 1,

    /// <summary>Con más reseñas primero.</summary>
    Reviews = 2,

    /// <summary>Más recientes primero.</summary>
    Newest = 3,

    /// <summary>Por nombre.</summary>
    Name = 4,

    /// <summary>Más cercanos primero.</summary>
    Distance = 5
}

/// <summary>Parámetros de búsqueda tal como llegan de la petición (se normalizan en el servicio).</summary>
public sealed class SearchCriteria
{
    /// <summary>Texto buscado.</summary>
    public string? Query { get; set; }

    /// <summary>Categoría.</summary>
    public string? Category { get; set; }

    /// <summary>Departamento.</summary>
    public string? Department { get; set; }

    /// <summary>Municipio.</summary>
    public string? Municipality { get; set; }

    /// <summary>Solo lo que está abierto ahora.</summary>
    public bool OpenNow { get; set; }

    /// <summary>Solo los verificados.</summary>
    public bool VerifiedOnly { get; set; }

    /// <summary>Calificación mínima.</summary>
    public int? MinRating { get; set; }

    /// <summary>Restringe a comercios o a lugares de interés; nulo = ambos.</summary>
    public ListingKind? Kind { get; set; }

    /// <summary>Orden.</summary>
    public SearchSort Sort { get; set; } = SearchSort.Relevance;

    /// <summary>Latitud.</summary>
    public double? Lat { get; set; }

    /// <summary>Longitud.</summary>
    public double? Lng { get; set; }

    /// <summary>Radio en kilómetros.</summary>
    public double? RadiusKm { get; set; }

    /// <summary>Número de página.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Elementos por página.</summary>
    public int PageSize { get; set; } = 20;
}

/// <summary>Consulta de búsqueda ya normalizada.</summary>
/// <param name="Text">Texto.</param>
/// <param name="CategoryIds">Identificadores de las categorías.</param>
/// <param name="DepartmentCode">Código DIVIPOLA del departamento.</param>
/// <param name="MunicipalityCode">Código DIVIPOLA del municipio.</param>
/// <param name="OpenNow">Solo lo que está abierto ahora.</param>
/// <param name="VerifiedOnly">Solo los verificados.</param>
/// <param name="MinRating">Calificación mínima.</param>
/// <param name="Sort">Orden.</param>
/// <param name="Latitude">Latitud.</param>
/// <param name="Longitude">Longitud.</param>
/// <param name="RadiusMeters">Radio en metros.</param>
/// <param name="ExcludeIds">Identificadores que se excluyen.</param>
/// <param name="Page">Número de página.</param>
/// <param name="PageSize">Elementos por página.</param>
/// <param name="UtcNow">Hora actual en UTC.</param>
/// <param name="LocalDate">Fecha en Colombia.</param>
/// <param name="LocalTime">Hora en Colombia.</param>
/// <param name="LocalDay">Día en Colombia.</param>
/// <param name="Kind">Tipo.</param>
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
    /// <summary>Si hay coordenadas.</summary>
    public bool HasGeo => Latitude is not null && Longitude is not null && RadiusMeters is not null;
}

/// <summary>Ámbitos de destacados que aplican a una búsqueda.</summary>
/// <param name="MunicipalityCode">Código DIVIPOLA del municipio.</param>
/// <param name="DepartmentCode">Código DIVIPOLA del departamento.</param>
public sealed record FeaturedScopeFilter(string? MunicipalityCode, string? DepartmentCode);

/// <summary>Datos base de la tarjeta de un negocio.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Name">Nombre.</param>
/// <param name="ShortDescription">Descripción corta.</param>
/// <param name="CategoryName">Nombre de la categoría.</param>
/// <param name="MunicipalityName">Nombre del municipio.</param>
/// <param name="DepartmentName">Nombre del departamento.</param>
/// <param name="Address">Dirección.</param>
/// <param name="Latitude">Latitud.</param>
/// <param name="Longitude">Longitud.</param>
/// <param name="RatingAverage">Calificación promedio.</param>
/// <param name="ReviewCount">Total de reseñas.</param>
/// <param name="IsVerified">Si está verificado.</param>
/// <param name="LogoKey">Clave del logo.</param>
/// <param name="CoverKey">Clave de la portada.</param>
/// <param name="DistanceMeters">Distancia en metros.</param>
/// <param name="Kind">Tipo.</param>
/// <param name="PlaceType">Tipo de lugar.</param>
/// <param name="Extras">Contenido adicional.</param>
public sealed record BusinessCardData(
    Guid Id, string Slug, string Name, string ShortDescription, string CategoryName, string MunicipalityName, string DepartmentName,
    string Address, double Latitude, double Longitude, decimal RatingAverage, int ReviewCount, bool IsVerified,
    string? LogoKey, string? CoverKey, double? DistanceMeters, ListingKind Kind = ListingKind.Business, PlaceType? PlaceType = null,
    CardExtras? Extras = null);

/// <summary>Reseña que se cita en la tarjeta: la mejor valorada y más reciente.</summary>
/// <param name="Comment">Comentario.</param>
/// <param name="AuthorName">Nombre del autor.</param>
/// <param name="Rating">Calificación.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
public sealed record CardReview(string Comment, string AuthorName, int Rating, DateTime CreatedAt);

/// <summary>Datos de decisión de la tarjeta, cargados en lote para una página de resultados.</summary>
/// <param name="Neighborhood">Barrio.</param>
/// <param name="Phone">Teléfono.</param>
/// <param name="WhatsApp">Número de WhatsApp.</param>
/// <param name="PublishedAt">Momento de publicación (UTC).</param>
/// <param name="GalleryKeys">Claves de las fotos de la galería.</param>
/// <param name="TopReview">Reseña destacada.</param>
/// <param name="Highlights">Reseñas destacadas.</param>
/// <param name="PriceFrom">Precio desde.</param>
/// <param name="Admission">Precio o condiciones de ingreso.</param>
/// <param name="SuggestedDuration">Duración sugerida de la visita.</param>
public sealed record CardExtras(
    string? Neighborhood, string? Phone, string? WhatsApp, DateTime? PublishedAt,
    IReadOnlyList<string> GalleryKeys, CardReview? TopReview, IReadOnlyList<string> Highlights, long? PriceFrom,
    string? Admission, string? SuggestedDuration)
{
    /// <summary>Valor vacío.</summary>
    public static readonly CardExtras Empty = new(null, null, null, null, [], null, [], null, null, null);
}

/// <summary>Tarjeta de un negocio lista para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Name">Nombre.</param>
/// <param name="ShortDescription">Descripción corta.</param>
/// <param name="CategoryName">Nombre de la categoría.</param>
/// <param name="MunicipalityName">Nombre del municipio.</param>
/// <param name="DepartmentName">Nombre del departamento.</param>
/// <param name="Address">Dirección.</param>
/// <param name="Latitude">Latitud.</param>
/// <param name="Longitude">Longitud.</param>
/// <param name="RatingAverage">Calificación promedio.</param>
/// <param name="ReviewCount">Total de reseñas.</param>
/// <param name="IsVerified">Si está verificado.</param>
/// <param name="LogoUrl">Dirección del logo.</param>
/// <param name="CoverUrl">Dirección de la portada.</param>
/// <param name="DistanceMeters">Distancia en metros.</param>
/// <param name="OpenState">Si está abierto.</param>
/// <param name="IsFeatured">Si está destacado.</param>
/// <param name="Kind">Tipo.</param>
/// <param name="PlaceType">Tipo de lugar.</param>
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

    /// <summary>Próximo cambio de estado.</summary>
    public OpenChange? NextChange { get; init; }

    /// <summary>Contenido adicional.</summary>
    public CardExtras Extras { get; init; } = CardExtras.Empty;

    /// <summary>Si es nuevo.</summary>
    public bool IsNew { get; init; }

    /// <summary>Si es un lugar de interés.</summary>
    public bool IsPlace => Kind == ListingKind.Place;

    /// <summary>URL pública según el tipo de ficha (/negocios o /lugares).</summary>
    public string Url => Business.PublicPath(Kind, Slug);
}

/// <summary>Horario y excepciones de un negocio.</summary>
/// <param name="Weekly">Horario semanal.</param>
/// <param name="Exceptions">Excepciones de horario.</param>
public sealed record ScheduleData(IReadOnlyList<HourInterval> Weekly, IReadOnlyList<HourExceptionRule> Exceptions);

/// <summary>Resultado de una búsqueda.</summary>
/// <param name="Results">Resultados.</param>
/// <param name="Featured">Destacados.</param>
/// <param name="Category">Categoría.</param>
/// <param name="Department">Departamento.</param>
/// <param name="Municipality">Municipio.</param>
/// <param name="RadiusKm">Radio en kilómetros.</param>
/// <param name="GeoIgnored">Si se ignoró la ubicación.</param>
/// <param name="Criteria">Criterios de búsqueda.</param>
public sealed record SearchResultDto(
    PagedResult<BusinessCardDto> Results,
    IReadOnlyList<BusinessCardDto> Featured,
    CategoryDto? Category,
    DepartmentDto? Department,
    MunicipalityDto? Municipality,
    double? RadiusKm,
    bool GeoIgnored,
    SearchCriteria Criteria);

/// <summary>Datos de la página de inicio.</summary>
/// <param name="Categories">Categorías.</param>
/// <param name="CategoryCounts">Negocios por categoría.</param>
/// <param name="Featured">Destacados.</param>
/// <param name="TopRated">Mejor calificados.</param>
/// <param name="Newest">Más recientes.</param>
/// <param name="PublishedCount">Total de publicados.</param>
/// <param name="Places">Lugares de interés.</param>
public sealed record HomeDto(
    IReadOnlyList<CategoryDto> Categories,
    IReadOnlyDictionary<int, int> CategoryCounts,
    IReadOnlyList<BusinessCardDto> Featured,
    IReadOnlyList<BusinessCardDto> TopRated,
    IReadOnlyList<BusinessCardDto> Newest,
    int PublishedCount,
    IReadOnlyList<BusinessCardDto> Places);

/// <summary>Recomendaciones locales de la página de inicio para la ciudad del visitante.</summary>
/// <param name="MunicipalityCode">Código DIVIPOLA del municipio.</param>
/// <param name="CityName">Nombre del municipio elegido.</param>
/// <param name="AreaName">Nombre de la zona.</param>
/// <param name="IsDepartmentFallback">Si se amplió la búsqueda a todo el departamento.</param>
/// <param name="TopRated">Mejor calificados.</param>
/// <param name="OpenNow">Solo lo que está abierto ahora.</param>
/// <param name="Places">Lugares de interés.</param>
public sealed record LocalPicksDto(
    string MunicipalityCode,
    string CityName,
    string AreaName,
    bool IsDepartmentFallback,
    IReadOnlyList<BusinessCardDto> TopRated,
    IReadOnlyList<BusinessCardDto> OpenNow,
    IReadOnlyList<BusinessCardDto> Places)
{
    /// <summary>Si no tiene contenido.</summary>
    public bool IsEmpty => TopRated.Count == 0 && OpenNow.Count == 0 && Places.Count == 0;
}

/// <summary>Negocios y lugares alrededor de una ficha, con los horarios resueltos en una sola consulta.</summary>
/// <param name="Businesses">Negocios.</param>
/// <param name="Places">Lugares de interés.</param>
public sealed record NearbyGroupsDto(IReadOnlyList<BusinessCardDto> Businesses, IReadOnlyList<BusinessCardDto> Places);

/// <summary>Categoría que se muestra en la ficha.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
public sealed record DetailCategory(int Id, string Name, string Slug);

/// <summary>Datos base de la ficha de un negocio.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="OwnerId">Identificador del propietario.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="ShortDescription">Descripción corta.</param>
/// <param name="Description">Descripción.</param>
/// <param name="Status">Estado.</param>
/// <param name="StatusReason">Motivo del estado.</param>
/// <param name="IsVerified">Si está verificado.</param>
/// <param name="PrimaryCategory">Categoría principal.</param>
/// <param name="SecondaryCategories">Categorías secundarias.</param>
/// <param name="MunicipalityCode">Código DIVIPOLA del municipio.</param>
/// <param name="MunicipalityName">Nombre del municipio.</param>
/// <param name="MunicipalitySlug">Slug del municipio.</param>
/// <param name="DepartmentCode">Código DIVIPOLA del departamento.</param>
/// <param name="DepartmentName">Nombre del departamento.</param>
/// <param name="DepartmentSlug">Slug del departamento.</param>
/// <param name="Address">Dirección.</param>
/// <param name="Neighborhood">Barrio.</param>
/// <param name="Latitude">Latitud.</param>
/// <param name="Longitude">Longitud.</param>
/// <param name="Phone">Teléfono.</param>
/// <param name="WhatsApp">Número de WhatsApp.</param>
/// <param name="Email">Correo electrónico.</param>
/// <param name="Website">Sitio web.</param>
/// <param name="FacebookUrl">Página de Facebook.</param>
/// <param name="InstagramUrl">Perfil de Instagram.</param>
/// <param name="TikTokUrl">Perfil de TikTok.</param>
/// <param name="XUrl">Perfil de X.</param>
/// <param name="YouTubeUrl">Canal de YouTube.</param>
/// <param name="LogoKey">Clave del logo.</param>
/// <param name="CoverKey">Clave de la portada.</param>
/// <param name="RatingAverage">Calificación promedio.</param>
/// <param name="ReviewCount">Total de reseñas.</param>
/// <param name="FavoriteCount">Veces guardado como favorito.</param>
/// <param name="UpdatedAt">Última actualización (UTC).</param>
/// <param name="Hours">Horario semanal.</param>
/// <param name="Exceptions">Excepciones de horario.</param>
/// <param name="Services">Productos y servicios.</param>
/// <param name="Gallery">Fotos de la galería.</param>
/// <param name="Kind">Tipo.</param>
/// <param name="Place">Datos del lugar de interés.</param>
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
    /// <summary>Si es un lugar de interés.</summary>
    public bool IsPlace => Kind == ListingKind.Place;

    /// <summary>Dirección.</summary>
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
/// <param name="Url">Dirección.</param>
/// <param name="Caption">Leyenda.</param>
/// <param name="Credit">Crédito de la foto.</param>
/// <param name="SourceUrl">Dirección de origen.</param>
public sealed record GalleryPhoto(string Url, string? Caption, string? Credit = null, string? SourceUrl = null);

/// <summary>Ficha de un negocio lista para mostrar.</summary>
/// <param name="Data">Datos base.</param>
/// <param name="LogoUrl">Dirección del logo.</param>
/// <param name="CoverUrl">Dirección de la portada.</param>
/// <param name="Gallery">Fotos de la galería.</param>
/// <param name="OpenState">Si está abierto.</param>
/// <param name="UpcomingExceptions">Próximas excepciones de horario.</param>
/// <param name="IsOwner">Si el usuario es el propietario.</param>
/// <param name="CanManage">Si el usuario puede gestionarlo.</param>
/// <param name="IsPubliclyVisible">Si es visible para todos.</param>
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
/// <param name="Detail">Detalle.</param>
/// <param name="RedirectPath">Ruta a la que se redirige.</param>
public sealed record DetailLookup(BusinessDetailDto? Detail, string? RedirectPath);

/// <summary>Consultas públicas del directorio.</summary>
public interface IDirectoryRepository
{
    /// <summary>Busca fichas.</summary>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<BusinessCardData>> SearchAsync(SearchQuery query, CancellationToken cancellationToken = default);

    /// <summary>Obtiene los destacados.</summary>
    /// <param name="filters">Filtros.</param>
    /// <param name="scope">Ámbito.</param>
    /// <param name="take">Máximo de elementos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BusinessCardData>> GetFeaturedAsync(SearchQuery filters, FeaturedScopeFilter scope, int take, CancellationToken cancellationToken = default);

    /// <summary>Obtiene los horarios indicados.</summary>
    /// <param name="businessIds">Identificadores de los negocios.</param>
    /// <param name="fromDate">Fecha inicial.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyDictionary<Guid, ScheduleData>> GetSchedulesAsync(IReadOnlyCollection<Guid> businessIds, DateOnly fromDate, CancellationToken cancellationToken = default);

    /// <summary>Obtiene una ficha.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BusinessDetailData?> GetDetailAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Ruta pública vigente (/negocios/… o /lugares/…) de una ficha a partir de un slug antiguo.</summary>
    /// <param name="oldSlug">Slug anterior.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<string?> FindRedirectPathAsync(string oldSlug, CancellationToken cancellationToken = default);

    /// <summary>Obtiene las fichas cercanas.</summary>
    /// <param name="latitude">Latitud.</param>
    /// <param name="longitude">Longitud.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="kind">Tipo.</param>
    /// <param name="radiusMeters">Radio en metros.</param>
    /// <param name="take">Máximo de elementos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BusinessCardData>> GetNearbyAsync(double latitude, double longitude, Guid excludeId, ListingKind? kind, double radiusMeters, int take, CancellationToken cancellationToken = default);

    /// <summary>Obtiene las tarjetas indicadas.</summary>
    /// <param name="ids">Identificadores.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BusinessCardData>> GetCardsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Cuenta las fichas publicadas.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> CountPublishedAsync(CancellationToken cancellationToken = default);
}
