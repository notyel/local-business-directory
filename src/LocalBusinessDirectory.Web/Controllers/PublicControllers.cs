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
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LocalBusinessDirectory.Web.Controllers;

[Route("")]
public sealed class HomeController(IDirectoryService directory, IAdvertisingService ads, IPlanAdminService plans) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromServices] UserLocation location, CancellationToken cancellationToken)
    {
        ViewData["Ad"] = await ads.ServeAsync(new AdContext(AdSlot.HomeBanner, null, null), cancellationToken);
        if (await location.GetCityAsync(cancellationToken) is { } city)
        {
            ViewData["LocalPicks"] = await directory.GetLocalPicksAsync(city.Code, cancellationToken);
        }

        return View(await directory.GetHomeAsync(cancellationToken));
    }

    /// <summary>
    /// Recomendaciones de una ciudad para la portada. Lo pide el navegador cuando detecta la ubicación del visitante
    /// en su primera visita, para mostrar lugares locales sin recargar la página.
    /// </summary>
    [HttpGet("inicio/cerca")]
    public async Task<IActionResult> LocalPicks([FromQuery(Name = "municipio")] string? municipalityCode, CancellationToken cancellationToken)
    {
        var picks = await directory.GetLocalPicksAsync(municipalityCode, cancellationToken);
        return picks is null || picks.IsEmpty ? NoContent() : PartialView("_LocalPicks", picks);
    }

    [HttpGet("planes")]
    public async Task<IActionResult> Plans(CancellationToken cancellationToken)
    {
        ViewData["Offers"] = (await plans.ListOffersAsync(cancellationToken)).Where(o => o.IsActive).ToList();
        return View((await plans.ListPlansAsync(cancellationToken)).Where(p => p.IsActive).ToList());
    }

    [HttpGet("privacidad")]
    public IActionResult Privacy() => View();

    [HttpGet("terminos")]
    public IActionResult Terms() => View();
}

[Route("error")]
public sealed class ErrorController : Controller
{
    [HttpGet("")]
    [HttpPost("")]
    public IActionResult Index()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        HttpContext.RequestServices.GetRequiredService<ILogger<ErrorController>>()
            .LogError(feature?.Error, "Error no controlado en {Path}", feature?.Path);
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View("Error", 500);
    }

    [HttpGet("{code:int}")]
    [HttpPost("{code:int}")]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        return View("Error", code);
    }
}

[Route("geo")]
public sealed class GeoController(IGeographyService geography) : Controller
{
    [HttpGet("municipios")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Municipalities([FromQuery(Name = "departamento")] string? departmentCode, [FromQuery(Name = "seleccionado")] string? selected, CancellationToken cancellationToken)
    {
        var list = string.IsNullOrWhiteSpace(departmentCode) ? [] : await geography.GetMunicipalitiesAsync(departmentCode, cancellationToken);
        ViewData["Selected"] = selected;
        return PartialView("_MunicipalityOptions", list);
    }

    /// <summary>Autocompletado de ciudades para el selector de ubicación y la búsqueda principal.</summary>
    [HttpGet("ciudades")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Cities([FromQuery] string? q, CancellationToken cancellationToken)
    {
        var list = await geography.SearchMunicipalitiesAsync(q, 8, cancellationToken);
        return Json(list.Select(m => new { code = m.Code, name = m.Name, department = m.DepartmentName, fullName = m.FullName }));
    }

    /// <summary>Municipio más cercano a unas coordenadas (detección automática de la ciudad del visitante).</summary>
    [HttpGet("cercano")]
    public async Task<IActionResult> Nearest([FromQuery] double lat, [FromQuery] double lng, CancellationToken cancellationToken)
    {
        var m = await geography.FindNearestMunicipalityAsync(lat, lng, cancellationToken);
        return m is null ? NotFound() : Json(new { code = m.Code, name = m.Name, department = m.DepartmentName, fullName = m.FullName });
    }
}

/// <summary>Ubicación preferida del visitante (país y ciudad), persistente en una cookie.</summary>
[Route("ubicacion")]
public sealed class LocationController(IGeographyService geography) : Controller
{
    [HttpPost("")]
    public async Task<IActionResult> Set([FromForm(Name = "municipio")] string? municipalityCode, [FromForm] string? returnUrl, CancellationToken cancellationToken)
    {
        var municipality = await geography.GetMunicipalityAsync(municipalityCode, cancellationToken);
        UserLocation.Save(Response, municipality?.Code);
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}

[Route("")]
public sealed class SearchController(
    IDirectoryService directory,
    ICategoryService categories,
    IGeographyService geography,
    IAdvertisingService ads,
    IAnalyticsService analytics) : AppController
{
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
    [HttpGet("buscar/avanzada")]
    public async Task<IActionResult> Advanced([FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var criteria = query.ToCriteria();
        var departmentCode = !string.IsNullOrWhiteSpace(query.Departamento)
            ? query.Departamento
            : query.Municipio is { Length: 5 } m ? m[..2] : null;
        var departments = await geography.GetDepartmentsAsync(cancellationToken);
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
            Categories = await categories.GetActiveTreeAsync(cancellationToken),
            Departments = departments,
            Municipalities = departmentCode is null ? [] : await geography.GetMunicipalitiesAsync(departmentCode, cancellationToken),
            DepartmentCode = departmentCode,
            ActiveFilters = new[] { !string.IsNullOrWhiteSpace(query.Q), query.Kind is not null, !string.IsNullOrWhiteSpace(query.Categoria),
                departmentCode is not null, query.Abierto, query.Verificado, query.Calificacion is not null, query.Lat is not null }.Count(x => x)
        });
    }

    /// <summary>Resultados parciales para la vista de mapa (actualización sin recargar).</summary>
    [HttpGet("buscar/resultados")]
    public async Task<IActionResult> Results([FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var model = await BuildAsync(query, cancellationToken);
        await TrackImpressionsAsync(model.Result, cancellationToken);
        return PartialView("_Results", model);
    }

    /// <summary>Directorio de lugares de interés: monumentos, plazas, playas, museos…</summary>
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

    [HttpGet("categorias")]
    public async Task<IActionResult> Categories(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Categorías de negocios";
        ViewData["Description"] = "Explora negocios de Colombia por categoría: restaurantes, salud, belleza, hogar, tecnología y más.";
        ViewData["Canonical"] = "/categorias";
        ViewData["Counts"] = await categories.GetPublishedCountsAsync(cancellationToken);
        return View(await categories.GetActiveTreeAsync(cancellationToken));
    }

    [HttpGet("categorias/{slug}")]
    public async Task<IActionResult> Category(string slug, [FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var category = await categories.GetActiveBySlugAsync(slug, cancellationToken);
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

    [HttpGet("directorio")]
    public async Task<IActionResult> Directory(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Directorio por departamento";
        ViewData["Description"] = "Directorio comercial de los 32 departamentos de Colombia y Bogotá D.C.";
        ViewData["Canonical"] = "/directorio";
        return View(await geography.GetDepartmentsAsync(cancellationToken));
    }

    [HttpGet("directorio/{departmentSlug}/{municipalitySlug?}/{categorySlug?}")]
    public async Task<IActionResult> Location(string departmentSlug, string? municipalitySlug, string? categorySlug, [FromQuery] SearchQueryModel query, CancellationToken cancellationToken)
    {
        var department = await geography.GetDepartmentBySlugAsync(departmentSlug, cancellationToken);
        if (department is null)
        {
            return NotFound();
        }

        MunicipalityDto? municipality = null;
        if (municipalitySlug is not null)
        {
            municipality = await geography.GetMunicipalityBySlugAsync(department.Code, municipalitySlug, cancellationToken);
            if (municipality is null)
            {
                return NotFound();
            }
        }

        CategoryDto? category = null;
        if (categorySlug is not null)
        {
            category = await categories.GetActiveBySlugAsync(categorySlug, cancellationToken);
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
            ViewData["MunicipalityLinks"] = await geography.GetMunicipalitiesAsync(department.Code, cancellationToken);
        }

        await TrackImpressionsAsync(model.Result, cancellationToken);
        return View("Index", model);
    }

    private static bool HasExtraFilters(SearchQueryModel q) =>
        !string.IsNullOrWhiteSpace(q.Q) || q.Abierto || q.Verificado || q.Calificacion is not null || q.Lat is not null || q.Orden != SearchSort.Relevance || q.Kind is not null;

    private async Task<SearchPageViewModel> BuildAsync(SearchQueryModel query, CancellationToken cancellationToken, string? heading = null,
        string? intro = null, IReadOnlyList<BreadcrumbItem>? breadcrumbs = null, string formAction = "/buscar")
    {
        var result = await directory.SearchAsync(query.ToCriteria(), cancellationToken);
        var categoryIds = result.Category is null ? null : await categories.GetSelfAndDescendantIdsAsync(result.Category.Id, cancellationToken);
        var ad = await ads.ServeAsync(new AdContext(AdSlot.SearchResults, result.Department?.Code, categoryIds), cancellationToken);
        return new SearchPageViewModel
        {
            Result = result,
            Categories = await categories.GetActiveTreeAsync(cancellationToken),
            Departments = await geography.GetDepartmentsAsync(cancellationToken),
            Municipalities = result.Department is null ? [] : await geography.GetMunicipalitiesAsync(result.Department.Code, cancellationToken),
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
        await analytics.RecordImpressionsAsync(ids, VisitorId.GetOrCreate(HttpContext), User.GetUserId(), cancellationToken);
    }
}

/// <summary>Parámetros de búsqueda en español tal como aparecen en la URL.</summary>
public sealed class SearchQueryModel
{
    public string? Q { get; set; }
    public string? Categoria { get; set; }
    public string? Departamento { get; set; }
    public string? Municipio { get; set; }
    public bool Abierto { get; set; }
    public bool Verificado { get; set; }
    public int? Calificacion { get; set; }
    public SearchSort Orden { get; set; } = SearchSort.Relevance;
    public double? Lat { get; set; }
    public double? Lng { get; set; }
    public double? Radio { get; set; }
    public int Pagina { get; set; } = 1;
    public string? Vista { get; set; }

    /// <summary>"negocio" o "lugar"; vacío = ambos.</summary>
    public string? Tipo { get; set; }

    public ListingKind? Kind => Tipo switch
    {
        "negocio" => ListingKind.Business,
        "lugar" => ListingKind.Place,
        _ => null
    };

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
    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug, [FromQuery(Name = "orden")] ReviewSort sort, [FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var lookup = await directory.GetDetailAsync(slug, userId, User.IsAdmin(), cancellationToken);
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

        var categoryIds = await categories.GetSelfAndDescendantIdsAsync(data.PrimaryCategory.Id, cancellationToken);
        var nearby = detail.IsPubliclyVisible
            ? await directory.GetNearbyGroupsAsync(data.Latitude, data.Longitude, data.Id, businesses: 8, places: 4, cancellationToken)
            : new NearbyGroupsDto([], []);
        var model = new BusinessPageViewModel
        {
            Detail = detail,
            Reviews = await reviews.GetPageAsync(data.Id, sort, page, cancellationToken),
            ViewerReview = userId is { } uid ? await reviews.GetViewerReviewAsync(data.Id, uid, cancellationToken) : null,
            IsFavorite = userId is { } fid && await favorites.IsFavoriteAsync(fid, data.Id, cancellationToken),
            HasPendingClaim = userId is { } cid && await claims.HasPendingAsync(cid, data.Id, cancellationToken),
            IsAuthenticated = userId is not null,
            EmailVerified = User.IsEmailVerified(),
            Ad = await ads.ServeAsync(new AdContext(AdSlot.BusinessDetail, data.DepartmentCode, categoryIds), cancellationToken),
            NearbyPlaces = nearby.Places,
            NearbyBusinesses = nearby.Businesses
        };

        if (detail.IsPubliclyVisible && !VisitorId.IsBot(HttpContext))
        {
            await analytics.RecordAsync(data.Id, BusinessEventType.View, VisitorId.GetOrCreate(HttpContext), userId, cancellationToken);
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
    [HttpGet("{slug}/menu")]
    public async Task<IActionResult> Menu(string slug, CancellationToken cancellationToken)
    {
        var lookup = await directory.GetDetailAsync(slug, User.GetUserId(), User.IsAdmin(), cancellationToken);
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

[Route("")]
public sealed class TrackingController(IAnalyticsService analytics, IAdvertisingService ads) : Controller
{
    /// <summary>Registro de interacciones con navigator.sendBeacon. Exento de CSRF: valida el origen y está limitado por IP.</summary>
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
            await analytics.RecordAsync(businessId, eventType, VisitorId.GetOrCreate(HttpContext), User.GetUserId(), cancellationToken);
        }

        return NoContent();
    }

    [HttpGet("anuncios/{id:guid}/clic")]
    public async Task<IActionResult> AdClick(Guid id, CancellationToken cancellationToken)
    {
        var target = await ads.ClickAsync(id, cancellationToken);
        return target is null ? NotFound() : Redirect(target);
    }
}
