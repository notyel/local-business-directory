using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Moderation;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Web.Infrastructure;
using LocalBusinessDirectory.Web.Models;
using LocalBusinessDirectory.Web.Resources;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LocalBusinessDirectory.Web.Controllers;

/// <summary>Inicio y páginas informativas.</summary>
/// <param name="directory">Dependencia <see cref="IDirectoryService"/>.</param>
/// <param name="ads">Dependencia <see cref="IAdvertisingService"/>.</param>
/// <param name="plans">Dependencia <see cref="IPlanAdminService"/>.</param>
[Route("")]
public sealed class HomeController(IDirectoryService directory, IAdvertisingService ads, IPlanAdminService plans) : AppController
{
    private readonly IDirectoryService _directory = directory ?? throw new ArgumentNullException(nameof(directory));
    private readonly IAdvertisingService _ads = ads ?? throw new ArgumentNullException(nameof(ads));
    private readonly IPlanAdminService _plans = plans ?? throw new ArgumentNullException(nameof(plans));

    /// <summary>Muestra el inicio.</summary>
    /// <param name="location">Ubicación.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromServices] IUserLocation location, CancellationToken cancellationToken)
    {
        ViewData["Ad"] = await _ads.ServeAsync(new AdContext(AdSlot.HomeBanner, null, null), cancellationToken);
        if (await location.GetCityAsync(cancellationToken) is { } city)
        {
            ViewData["LocalPicks"] = await _directory.GetLocalPicksAsync(city.Code, cancellationToken);
        }

        return View(await _directory.GetHomeAsync(cancellationToken));
    }

    /// <summary>
    /// Recomendaciones de una ciudad para la portada. Lo pide el navegador cuando detecta la ubicación del visitante
    /// en su primera visita, para mostrar lugares locales sin recargar la página.
    /// </summary>
    /// <param name="municipalityCode">Código DIVIPOLA del municipio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("inicio/cerca")]
    public async Task<IActionResult> LocalPicks([FromQuery(Name = "municipio")] string? municipalityCode, CancellationToken cancellationToken)
    {
        var picks = await _directory.GetLocalPicksAsync(municipalityCode, cancellationToken);
        return picks is null || picks.IsEmpty ? NoContent() : PartialView("_LocalPicks", picks);
    }

    /// <summary>Muestra los planes.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("planes")]
    public async Task<IActionResult> Plans(CancellationToken cancellationToken)
    {
        ViewData["Offers"] = (await _plans.ListOffersAsync(cancellationToken)).Where(o => o.IsActive).ToList();
        return View((await _plans.ListPlansAsync(cancellationToken)).Where(p => p.IsActive).ToList());
    }

    /// <summary>Muestra la política de privacidad.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("privacidad")]
    public IActionResult Privacy() => View();

    /// <summary>Muestra los términos.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("terminos")]
    public IActionResult Terms() => View();
}

/// <summary>Páginas de error.</summary>
[Route("error")]
public sealed class ErrorController : Controller
{
    /// <summary>Muestra el error no controlado.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    [HttpPost("")]
    public IActionResult Index()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        HttpContext.RequestServices.GetRequiredService<ILogger<ErrorController>>()
            .LogError(feature?.Error, LogMessages.ErrorNoControladoEn, feature?.Path);
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View("Error", 500);
    }

    /// <summary>Muestra la página de un código de estado.</summary>
    /// <param name="code">Código.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{code:int}")]
    [HttpPost("{code:int}")]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        return View("Error", code);
    }
}

/// <summary>Consulta de municipios.</summary>
/// <param name="geography">Dependencia <see cref="IGeographyService"/>.</param>
[Route("geo")]
public sealed class GeoController(IGeographyService geography) : Controller
{
    private readonly IGeographyService _geography = geography ?? throw new ArgumentNullException(nameof(geography));

    /// <summary>Devuelve los municipios de un departamento.</summary>
    /// <param name="departmentCode">Código DIVIPOLA del departamento.</param>
    /// <param name="selected">Valor seleccionado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("municipios")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Municipalities([FromQuery(Name = "departamento")] string? departmentCode, [FromQuery(Name = "seleccionado")] string? selected, CancellationToken cancellationToken)
    {
        var list = string.IsNullOrWhiteSpace(departmentCode) ? [] : await _geography.GetMunicipalitiesAsync(departmentCode, cancellationToken);
        ViewData["Selected"] = selected;
        return PartialView("_MunicipalityOptions", list);
    }

    /// <summary>Autocompletado de ciudades para el selector de ubicación y la búsqueda principal.</summary>
    /// <param name="q">Texto buscado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("ciudades")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Cities([FromQuery] string? q, CancellationToken cancellationToken)
    {
        var list = await _geography.SearchMunicipalitiesAsync(q, 8, cancellationToken);
        return Json(list.Select(m => new { code = m.Code, name = m.Name, department = m.DepartmentName, fullName = m.FullName }));
    }

    /// <summary>Municipio más cercano a unas coordenadas (detección automática de la ciudad del visitante).</summary>
    /// <param name="lat">Latitud.</param>
    /// <param name="lng">Longitud.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("cercano")]
    public async Task<IActionResult> Nearest([FromQuery] double lat, [FromQuery] double lng, CancellationToken cancellationToken)
    {
        var m = await _geography.FindNearestMunicipalityAsync(lat, lng, cancellationToken);
        return m is null ? NotFound() : Json(new { code = m.Code, name = m.Name, department = m.DepartmentName, fullName = m.FullName });
    }
}

/// <summary>Ubicación preferida del visitante (país y ciudad), persistente en una cookie.</summary>
/// <param name="geography">Dependencia <see cref="IGeographyService"/>.</param>
[Route("ubicacion")]
public sealed class LocationController(IGeographyService geography) : Controller
{
    private readonly IGeographyService _geography = geography ?? throw new ArgumentNullException(nameof(geography));

    /// <summary>Guarda la ubicación elegida.</summary>
    /// <param name="municipalityCode">Código DIVIPOLA del municipio.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("")]
    public async Task<IActionResult> Set([FromForm(Name = "municipio")] string? municipalityCode, [FromForm] string? returnUrl, CancellationToken cancellationToken)
    {
        var municipality = await _geography.GetMunicipalityAsync(municipalityCode, cancellationToken);
        UserLocation.Save(Response, municipality?.Code);
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}

/// <summary>Búsqueda, categorías y directorio.</summary>
/// <param name="directory">Dependencia <see cref="IDirectoryService"/>.</param>
/// <param name="categories">Dependencia <see cref="ICategoryService"/>.</param>
/// <param name="geography">Dependencia <see cref="IGeographyService"/>.</param>
/// <param name="ads">Dependencia <see cref="IAdvertisingService"/>.</param>
/// <param name="analytics">Dependencia <see cref="IAnalyticsService"/>.</param>
[Route("")]
public sealed class SearchController(
    IDirectoryService directory,
    ICategoryService categories,
    IGeographyService geography,
    IAdvertisingService ads,
    IAnalyticsService analytics) : AppController
{
    private readonly IDirectoryService _directory = directory ?? throw new ArgumentNullException(nameof(directory));
    private readonly ICategoryService _categories = categories ?? throw new ArgumentNullException(nameof(categories));
    private readonly IGeographyService _geography = geography ?? throw new ArgumentNullException(nameof(geography));
    private readonly IAdvertisingService _ads = ads ?? throw new ArgumentNullException(nameof(ads));
    private readonly IAnalyticsService _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));

    /// <summary>Muestra los resultados de búsqueda.</summary>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("buscar")]
    public async Task<IActionResult> Index([FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var model = await BuildAsync(query, cancellationToken);
        ViewData["Title"] = model.Heading;
        ViewData["Robots"] = "noindex,follow";
        ViewData["Canonical"] = "/buscar";
        await TrackImpressionsAsync(model.Result, cancellationToken);
        return View(model);
    }

    /// <summary>
    /// Búsqueda avanzada: formulario completo con vista propia. Se precarga con los parámetros recibidos (por ejemplo,
    /// al llegar desde los resultados) y envía a /buscar, que muestra los resultados.
    /// </summary>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("buscar/avanzada")]
    public async Task<IActionResult> Advanced([FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var criteria = query.ToCriteria();
        var departmentCode = !string.IsNullOrWhiteSpace(query.Departamento)
            ? query.Departamento
            : query.Municipio is { Length: 5 } m ? m[..2] : null;
        var departments = await _geography.GetDepartmentsAsync(cancellationToken);
        if (departmentCode is not null && departments.All(d => d.Code != departmentCode))
        {
            departmentCode = null;
        }

        ViewData["Title"] = "Búsqueda avanzada";
        ViewData["Description"] = "Busca negocios y lugares de interés de Colombia por categoría, ciudad, distancia, calificación y horario.";
        ViewData["Robots"] = "noindex,follow";
        ViewData["Canonical"] = "/buscar/avanzada";
        return View(new AdvancedSearchViewModel
        {
            Criteria = criteria,
            Categories = await _categories.GetActiveTreeAsync(cancellationToken),
            Departments = departments,
            Municipalities = departmentCode is null ? [] : await _geography.GetMunicipalitiesAsync(departmentCode, cancellationToken),
            DepartmentCode = departmentCode,
            ActiveFilters = new[] { !string.IsNullOrWhiteSpace(query.Q), query.Kind is not null, !string.IsNullOrWhiteSpace(query.Categoria),
                departmentCode is not null, query.Abierto, query.Verificado, query.Calificacion is not null, query.Lat is not null }.Count(x => x)
        });
    }

    /// <summary>Resultados parciales para la vista de mapa (actualización sin recargar).</summary>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("buscar/resultados")]
    public async Task<IActionResult> Results([FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var model = await BuildAsync(query, cancellationToken);
        await TrackImpressionsAsync(model.Result, cancellationToken);
        return PartialView("_Results", model);
    }

    /// <summary>Directorio de lugares de interés: monumentos, plazas, playas, museos…</summary>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("lugares")]
    public async Task<IActionResult> Places([FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        query.Tipo = "lugar";
        var model = await BuildAsync(query, cancellationToken, heading: "Lugares de interés",
            intro: "Monumentos, sitios históricos, plazas, parques, playas, museos y puntos emblemáticos de Colombia.",
            breadcrumbs: [new("Inicio", "/"), new("Lugares de interés", null)], formAction: "/lugares");
        ViewData["Title"] = "Lugares de interés y atractivos turísticos en Colombia";
        ViewData["Description"] = "Descubre monumentos, sitios históricos, plazas, parques, playas y museos de Colombia: historia, horarios, cómo llegar y reseñas.";
        ViewData["Canonical"] = "/lugares";
        if (model.Result.Results.TotalCount == 0 || query.Pagina > 1 || !string.IsNullOrWhiteSpace(query.Q) || query.Abierto || query.Calificacion is not null || query.Lat is not null)
        {
            ViewData["Robots"] = "noindex,follow";
        }

        await TrackImpressionsAsync(model.Result, cancellationToken);
        return View("Index", model);
    }

    /// <summary>Muestra las categorías.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("categorias")]
    public async Task<IActionResult> Categories(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Categorías de negocios";
        ViewData["Description"] = "Explora negocios de Colombia por categoría: restaurantes, salud, belleza, hogar, tecnología y más.";
        ViewData["Canonical"] = "/categorias";
        ViewData["Counts"] = await _categories.GetPublishedCountsAsync(cancellationToken);
        return View(await _categories.GetActiveTreeAsync(cancellationToken));
    }

    /// <summary>Muestra los negocios de una categoría.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("categorias/{slug}")]
    public async Task<IActionResult> Category(string slug, [FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var category = await _categories.GetActiveBySlugAsync(slug, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        query.Categoria = slug;
        var model = await BuildAsync(query, cancellationToken, heading: category.Name,
            intro: category.Description ?? $"{category.Name} en Colombia: ubicación, horarios, cómo llegar y reseñas.",
            breadcrumbs: [new("Inicio", "/"), new("Categorías", "/categorias"), new(category.Name, null)],
            formAction: $"/categorias/{slug}");
        ViewData["Title"] = $"{category.Name} en Colombia";
        ViewData["Description"] = $"Encuentra {category.Name.ToLowerInvariant()} en Colombia: dirección, horarios, teléfono y reseñas.";
        ViewData["Canonical"] = $"/categorias/{slug}";
        if (model.Result.Results.TotalCount == 0 || query.Pagina > 1 || HasExtraFilters(query))
        {
            ViewData["Robots"] = "noindex,follow";
        }

        await TrackImpressionsAsync(model.Result, cancellationToken);
        return View("Index", model);
    }

    /// <summary>Muestra el directorio por departamento.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("directorio")]
    public async Task<IActionResult> Directory(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Directorio por departamento";
        ViewData["Description"] = "Directorio comercial de los 32 departamentos de Colombia y Bogotá D.C.";
        ViewData["Canonical"] = "/directorio";
        return View(await _geography.GetDepartmentsAsync(cancellationToken));
    }

    /// <summary>Muestra los negocios de una ubicación.</summary>
    /// <param name="departmentSlug">Slug del departamento.</param>
    /// <param name="municipalitySlug">Slug del municipio.</param>
    /// <param name="categorySlug">Slug de la categoría.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("directorio/{departmentSlug}/{municipalitySlug?}/{categorySlug?}")]
    public async Task<IActionResult> Location(string departmentSlug, string? municipalitySlug, string? categorySlug, [FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var department = await _geography.GetDepartmentBySlugAsync(departmentSlug, cancellationToken);
        if (department is null)
        {
            return NotFound();
        }

        MunicipalityDto? municipality = null;
        if (municipalitySlug is not null)
        {
            municipality = await _geography.GetMunicipalityBySlugAsync(department.Code, municipalitySlug, cancellationToken);
            if (municipality is null)
            {
                return NotFound();
            }
        }

        CategoryDto? category = null;
        if (categorySlug is not null)
        {
            category = await _categories.GetActiveBySlugAsync(categorySlug, cancellationToken);
            if (category is null || municipality is null)
            {
                return NotFound();
            }
        }

        query.Departamento = department.Code;
        query.Municipio = municipality?.Code;
        query.Categoria = category?.Slug;
        var place = municipality is null ? department.Name : $"{municipality.Name}, {department.Name}";
        var heading = category is null ? $"Negocios en {place}" : $"{category.Name} en {place}";
        var path = $"/directorio/{department.Slug}" + (municipality is null ? string.Empty : $"/{municipality.Slug}") + (category is null ? string.Empty : $"/{category.Slug}");

        var crumbs = new List<BreadcrumbItem> { new("Inicio", "/"), new("Directorio", "/directorio"), new(department.Name, $"/directorio/{department.Slug}") };
        if (municipality is not null)
        {
            crumbs.Add(new(municipality.Name, $"/directorio/{department.Slug}/{municipality.Slug}"));
        }

        if (category is not null)
        {
            crumbs.Add(new(category.Name, null));
        }

        var model = await BuildAsync(query, cancellationToken, heading: heading,
            intro: $"Directorio de {(category?.Name.ToLowerInvariant() ?? "negocios")} en {place}: direcciones, horarios, teléfonos y opiniones.",
            breadcrumbs: crumbs, formAction: path);
        ViewData["Title"] = heading;
        ViewData["Description"] = $"{heading}: encuentra direcciones, horarios, teléfonos, WhatsApp y reseñas de negocios locales.";
        ViewData["Canonical"] = path;
        if (model.Result.Results.TotalCount == 0 || query.Pagina > 1 || HasExtraFilters(query))
        {
            ViewData["Robots"] = "noindex,follow";
        }

        if (municipality is null && category is null)
        {
            ViewData["MunicipalityLinks"] = await _geography.GetMunicipalitiesAsync(department.Code, cancellationToken);
        }

        await TrackImpressionsAsync(model.Result, cancellationToken);
        return View("Index", model);
    }

    private static bool HasExtraFilters(SearchQueryModel q) =>
        !string.IsNullOrWhiteSpace(q.Q) || q.Abierto || q.Verificado || q.Calificacion is not null || q.Lat is not null || q.Orden != SearchSort.Relevance || q.Kind is not null;

    private async Task<SearchPageViewModel> BuildAsync(SearchQueryModel query, CancellationToken cancellationToken, string? heading = null,
        string? intro = null, IReadOnlyList<BreadcrumbItem>? breadcrumbs = null, string formAction = "/buscar")
    {
        var result = await _directory.SearchAsync(query.ToCriteria(), cancellationToken);
        var categoryIds = result.Category is null ? null : await _categories.GetSelfAndDescendantIdsAsync(result.Category.Id, cancellationToken);
        var ad = await _ads.ServeAsync(new AdContext(AdSlot.SearchResults, result.Department?.Code, categoryIds), cancellationToken);
        return new SearchPageViewModel
        {
            Result = result,
            Categories = await _categories.GetActiveTreeAsync(cancellationToken),
            Departments = await _geography.GetDepartmentsAsync(cancellationToken),
            Municipalities = result.Department is null ? [] : await _geography.GetMunicipalitiesAsync(result.Department.Code, cancellationToken),
            Ad = ad,
            Heading = heading ?? (result.Criteria.Query is { } q ? $"Resultados para “{q}”" : result.Municipality is { } city ? $"Explora {city.Name}" : "Explorar"),
            Intro = intro,
            Breadcrumbs = breadcrumbs ?? [],
            FormAction = formAction,
            MapView = query.Vista == "mapa"
        };
    }

    private async Task TrackImpressionsAsync(SearchResultDto result, CancellationToken cancellationToken)
    {
        if (VisitorId.IsBot(HttpContext))
        {
            return;
        }

        var ids = result.Results.Items.Select(i => i.Id).Concat(result.Featured.Select(f => f.Id)).ToList();
        await _analytics.RecordImpressionsAsync(ids, VisitorId.GetOrCreate(HttpContext), User.GetUserId(), cancellationToken);
    }
}

/// <summary>Parámetros de búsqueda en español tal como aparecen en la URL.</summary>
public sealed class SearchQueryModel
{
    /// <summary>Texto buscado.</summary>
    public string? Q { get; set; }

    /// <summary>Slug de la categoría.</summary>
    public string? Categoria { get; set; }

    /// <summary>Código del departamento.</summary>
    public string? Departamento { get; set; }

    /// <summary>Código del municipio.</summary>
    public string? Municipio { get; set; }

    /// <summary>Solo lo que está abierto ahora.</summary>
    public bool Abierto { get; set; }

    /// <summary>Solo los verificados.</summary>
    public bool Verificado { get; set; }

    /// <summary>Calificación mínima.</summary>
    public int? Calificacion { get; set; }

    /// <summary>Orden de los resultados.</summary>
    public SearchSort Orden { get; set; } = SearchSort.Relevance;

    /// <summary>Latitud.</summary>
    public double? Lat { get; set; }

    /// <summary>Longitud.</summary>
    public double? Lng { get; set; }

    /// <summary>Radio en kilómetros.</summary>
    public double? Radio { get; set; }

    /// <summary>Número de página.</summary>
    public int Pagina { get; set; } = 1;

    /// <summary>Vista de lista o mapa.</summary>
    public string? Vista { get; set; }

    /// <summary>"negocio" o "lugar"; vacío = ambos.</summary>
    public string? Tipo { get; set; }

    /// <summary>Tipo.</summary>
    public ListingKind? Kind => Tipo switch
    {
        "negocio" => ListingKind.Business,
        "lugar" => ListingKind.Place,
        _ => null
    };

    /// <summary>Convierte los parámetros en criterios de búsqueda.</summary>
    /// <returns>Los datos solicitados (<see cref="SearchCriteria"/>).</returns>
    public SearchCriteria ToCriteria() => new()
    {
        Query = Q,
        Category = Categoria,
        Department = Departamento,
        Municipality = Municipio,
        OpenNow = Abierto,
        VerifiedOnly = Verificado,
        MinRating = Calificacion,
        Sort = Orden,
        Lat = Lat,
        Lng = Lng,
        RadiusKm = Radio,
        Kind = Kind,
        Page = Pagina,
        PageSize = 20
    };
}

/// <summary>Fichas de negocios.</summary>
/// <param name="directory">Dependencia <see cref="IDirectoryService"/>.</param>
/// <param name="reviews">Dependencia <see cref="IReviewService"/>.</param>
/// <param name="favorites">Dependencia <see cref="IFavoriteService"/>.</param>
/// <param name="claims">Dependencia <see cref="IOwnershipClaimService"/>.</param>
/// <param name="ads">Dependencia <see cref="IAdvertisingService"/>.</param>
/// <param name="categories">Dependencia <see cref="ICategoryService"/>.</param>
/// <param name="analytics">Dependencia <see cref="IAnalyticsService"/>.</param>
[Route("negocios")]
public sealed class BusinessesController(
    IDirectoryService directory,
    IReviewService reviews,
    IFavoriteService favorites,
    IOwnershipClaimService claims,
    IAdvertisingService ads,
    ICategoryService categories,
    IAnalyticsService analytics) : AppController
{
    private readonly IDirectoryService _directory = directory ?? throw new ArgumentNullException(nameof(directory));
    private readonly IReviewService _reviews = reviews ?? throw new ArgumentNullException(nameof(reviews));
    private readonly IFavoriteService _favorites = favorites ?? throw new ArgumentNullException(nameof(favorites));
    private readonly IOwnershipClaimService _claims = claims ?? throw new ArgumentNullException(nameof(claims));
    private readonly IAdvertisingService _ads = ads ?? throw new ArgumentNullException(nameof(ads));
    private readonly ICategoryService _categories = categories ?? throw new ArgumentNullException(nameof(categories));
    private readonly IAnalyticsService _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));

    /// <summary>Muestra la ficha de un negocio.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="sort">Orden.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug, [FromQuery(Name = "orden")] ReviewSort sort, [FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var lookup = await _directory.GetDetailAsync(slug, userId, User.IsAdmin(), cancellationToken);
        if (lookup.RedirectPath is not null)
        {
            return RedirectPermanent(lookup.RedirectPath + Request.QueryString);
        }

        if (lookup.Detail is null)
        {
            return NotFound();
        }

        var detail = lookup.Detail;
        var data = detail.Data;
        if (data.IsPlace)
        {
            // Un lugar de interés tiene su propio perfil y URL canónica.
            return RedirectPermanent(data.Url + Request.QueryString);
        }

        var categoryIds = await _categories.GetSelfAndDescendantIdsAsync(data.PrimaryCategory.Id, cancellationToken);
        var nearby = detail.IsPubliclyVisible
            ? await _directory.GetNearbyGroupsAsync(data.Latitude, data.Longitude, data.Id, businesses: 8, places: 4, cancellationToken)
            : new NearbyGroupsDto([], []);
        var model = new BusinessPageViewModel
        {
            Detail = detail,
            Reviews = await _reviews.GetPageAsync(data.Id, sort, page, cancellationToken),
            ViewerReview = userId is { } uid ? await _reviews.GetViewerReviewAsync(data.Id, uid, cancellationToken) : null,
            IsFavorite = userId is { } fid && await _favorites.IsFavoriteAsync(fid, data.Id, cancellationToken),
            HasPendingClaim = userId is { } cid && await _claims.HasPendingAsync(cid, data.Id, cancellationToken),
            IsAuthenticated = userId is not null,
            EmailVerified = User.IsEmailVerified(),
            Ad = await _ads.ServeAsync(new AdContext(AdSlot.BusinessDetail, data.DepartmentCode, categoryIds), cancellationToken),
            NearbyPlaces = nearby.Places,
            NearbyBusinesses = nearby.Businesses
        };

        if (detail.IsPubliclyVisible && !VisitorId.IsBot(HttpContext))
        {
            await _analytics.RecordAsync(data.Id, BusinessEventType.View, VisitorId.GetOrCreate(HttpContext), userId, cancellationToken);
        }

        ViewData["Title"] = $"{data.Name} en {data.MunicipalityName}";
        ViewData["Description"] = SeoText.BusinessDescription(data.ShortDescription, data.PrimaryCategory.Name, data.Neighborhood, data.MunicipalityName, data.DepartmentName);
        ViewData["Canonical"] = data.Url;
        ViewData["OgImage"] = detail.CoverUrl ?? detail.LogoUrl ?? (detail.SearchEngineVisibility ? detail.Gallery.Select(g => g.Url).FirstOrDefault() : null);
        ViewData["OgType"] = "business.business";
        if (!detail.IsPubliclyVisible || page > 1 || sort != ReviewSort.Newest)
        {
            ViewData["Robots"] = "noindex,follow";
        }
        else if (detail.SearchEngineVisibility)
        {
            // Beneficio de los planes de pago: los buscadores pueden mostrar fotos grandes y fragmentos completos.
            ViewData["Robots"] = "index,follow,max-image-preview:large,max-snippet:-1";
        }

        return View(model);
    }

    /// <summary>Menú completo de productos y servicios: la ficha muestra solo los primeros y enlaza aquí.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{slug}/menu")]
    public async Task<IActionResult> Menu(string slug, CancellationToken cancellationToken)
    {
        var lookup = await _directory.GetDetailAsync(slug, User.GetUserId(), User.IsAdmin(), cancellationToken);
        if (lookup.RedirectPath is not null)
        {
            return RedirectPermanent(lookup.RedirectPath + "/menu");
        }

        if (lookup.Detail is not { } detail)
        {
            return NotFound();
        }

        var data = detail.Data;
        if (data.IsPlace || data.Services.Count == 0)
        {
            return Redirect(data.Url);
        }

        ViewData["Title"] = $"Menú y productos de {data.Name} en {data.MunicipalityName}";
        ViewData["Description"] = $"{data.Services.Count} productos y servicios de {data.Name} en {data.MunicipalityName}"
            + (detail.HasMenuCategories ? $": {string.Join(", ", detail.Menu.Take(4).Select(m => m.Name.ToLowerInvariant()))} y más." : ", con precios y fotos.");
        ViewData["Canonical"] = data.Url + "/menu";
        ViewData["OgImage"] = detail.CoverUrl ?? detail.LogoUrl;
        if (!detail.IsPubliclyVisible)
        {
            ViewData["Robots"] = "noindex,follow";
        }

        return View(detail);
    }
}

/// <summary>Registro de eventos de estadísticas.</summary>
/// <param name="analytics">Dependencia <see cref="IAnalyticsService"/>.</param>
/// <param name="ads">Dependencia <see cref="IAdvertisingService"/>.</param>
[Route("")]
public sealed class TrackingController(IAnalyticsService analytics, IAdvertisingService ads) : Controller
{
    private readonly IAnalyticsService _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
    private readonly IAdvertisingService _ads = ads ?? throw new ArgumentNullException(nameof(ads));

    /// <summary>Registro de interacciones con navigator.sendBeacon. Exento de CSRF: valida el origen y está limitado por IP.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="type">Tipo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("a/evento")]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting(RateLimitPolicies.Tracking)]
    public async Task<IActionResult> Event([FromForm] Guid businessId, [FromForm] string type, CancellationToken cancellationToken)
    {
        var origin = Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && !string.Equals(origin, $"{Request.Scheme}://{Request.Host}", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest();
        }

        if (!Enum.TryParse<BusinessEventType>(type, ignoreCase: true, out var eventType) || !Enum.IsDefined(eventType) ||
            eventType is BusinessEventType.View or BusinessEventType.SearchImpression)
        {
            return BadRequest();
        }

        if (!VisitorId.IsBot(HttpContext))
        {
            await _analytics.RecordAsync(businessId, eventType, VisitorId.GetOrCreate(HttpContext), User.GetUserId(), cancellationToken);
        }

        return NoContent();
    }

    /// <summary>Registra el clic en un anuncio y redirige.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("anuncios/{id:guid}/clic")]
    public async Task<IActionResult> AdClick(Guid id, CancellationToken cancellationToken)
    {
        var target = await _ads.ClickAsync(id, cancellationToken);
        return target is null ? NotFound() : Redirect(target);
    }
}
