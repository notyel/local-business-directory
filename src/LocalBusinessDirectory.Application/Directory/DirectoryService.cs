using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Geography;
using Microsoft.Extensions.Caching.Memory;

namespace LocalBusinessDirectory.Application.Directory;

/// <summary>Búsqueda y fichas públicas del directorio.</summary>
public interface IDirectoryService
{
    /// <summary>Busca fichas.</summary>
    /// <param name="criteria">Criterios.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="SearchResultDto"/>).</returns>
    Task<SearchResultDto> SearchAsync(SearchCriteria criteria, CancellationToken cancellationToken = default);

    /// <summary>Datos de la página de inicio.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="HomeDto"/>).</returns>
    Task<HomeDto> GetHomeAsync(CancellationToken cancellationToken = default);

    /// <summary>Obtiene una ficha.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="viewerId">Identificador del visitante con sesión.</param>
    /// <param name="viewerIsAdmin">Si el visitante es administrador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="DetailLookup"/>).</returns>
    Task<DetailLookup> GetDetailAsync(string slug, Guid? viewerId, bool viewerIsAdmin, CancellationToken cancellationToken = default);

    /// <summary>Obtiene las tarjetas en el orden indicado.</summary>
    /// <param name="ids">Identificadores.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BusinessCardDto>> GetCardsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Recomendaciones para la ciudad del visitante (mejor calificados, abiertos ahora y lugares para visitar).</summary>
    /// <param name="municipalityCode">Código DIVIPOLA del municipio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<LocalPicksDto?> GetLocalPicksAsync(string? municipalityCode, CancellationToken cancellationToken = default);

    /// <summary>Negocios y lugares de interés alrededor de una ficha.</summary>
    /// <param name="latitude">Latitud.</param>
    /// <param name="longitude">Longitud.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="businesses">Negocios.</param>
    /// <param name="places">Lugares de interés.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="NearbyGroupsDto"/>).</returns>
    Task<NearbyGroupsDto> GetNearbyGroupsAsync(double latitude, double longitude, Guid excludeId, int businesses, int places, CancellationToken cancellationToken = default);

    /// <summary>Fichas publicadas cercanas a un punto (lugares relacionados, negocios alrededor de un atractivo).</summary>
    /// <param name="latitude">Latitud.</param>
    /// <param name="longitude">Longitud.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="kind">Tipo.</param>
    /// <param name="take">Máximo de elementos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BusinessCardDto>> GetNearbyAsync(double latitude, double longitude, Guid excludeId, ListingKind? kind, int take, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IDirectoryService"/>.</summary>
/// <param name="repository">Dependencia <see cref="IDirectoryRepository"/>.</param>
/// <param name="categories">Dependencia <see cref="ICategoryService"/>.</param>
/// <param name="geography">Dependencia <see cref="IGeographyService"/>.</param>
/// <param name="storage">Dependencia <see cref="IFileStorage"/>.</param>
/// <param name="planLimits">Dependencia <see cref="IPlanLimitService"/>.</param>
/// <param name="cache">Dependencia <see cref="IMemoryCache"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class DirectoryService(
    IDirectoryRepository repository,
    ICategoryService categories,
    IGeographyService geography,
    IFileStorage storage,
    IPlanLimitService planLimits,
    IMemoryCache cache,
    IClock clock) : IDirectoryService
{
    private readonly IDirectoryRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly ICategoryService _categories = categories ?? throw new ArgumentNullException(nameof(categories));
    private readonly IGeographyService _geography = geography ?? throw new ArgumentNullException(nameof(geography));
    private readonly IFileStorage _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    private readonly IPlanLimitService _planLimits = planLimits ?? throw new ArgumentNullException(nameof(planLimits));
    private readonly IMemoryCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <summary>
    /// La portada y las recomendaciones por ciudad son iguales para todos los visitantes: se guardan unos minutos en
    /// memoria. Así la página más visitada no consulta la base de datos en cada visita (antes: 11-12 consultas).
    /// </summary>
    public static readonly TimeSpan HomeCacheDuration = TimeSpan.FromMinutes(2);

    /// <summary>Recomendados que se muestran.</summary>
    public const int LocalPicksSize = 8;

    /// <summary>Radios de búsqueda permitidos, en kilómetros.</summary>
    public static readonly int[] AllowedRadiiKm = [1, 2, 5, 10, 25, 50];

    /// <summary>Radio de búsqueda predeterminado, en kilómetros.</summary>
    public const int DefaultRadiusKm = 5;

    /// <summary>Longitud máxima de la búsqueda.</summary>
    public const int MaxQueryLength = 100;

    /// <summary>Cupos de destacados.</summary>
    public const int FeaturedSlots = 3;

    /// <summary>Radio de cercanía, en metros.</summary>
    public const double NearbyRadiusMeters = 3000;

    /// <inheritdoc />
    public async Task<SearchResultDto> SearchAsync(SearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = Paging.Normalize(criteria.Page, criteria.PageSize);
        criteria.Page = page;
        criteria.PageSize = pageSize;

        var text = criteria.Query?.Trim();
        if (text?.Length > MaxQueryLength)
        {
            text = text[..MaxQueryLength];
        }

        criteria.Query = string.IsNullOrWhiteSpace(text) ? null : text;

        CategoryDto? category = null;
        IReadOnlyList<int>? categoryIds = null;
        if (!string.IsNullOrWhiteSpace(criteria.Category))
        {
            category = await _categories.GetActiveBySlugAsync(criteria.Category, cancellationToken).ConfigureAwait(false);
            categoryIds = category is null ? [-1] : await _categories.GetSelfAndDescendantIdsAsync(category.Id, cancellationToken).ConfigureAwait(false);
        }

        var municipality = await _geography.GetMunicipalityAsync(criteria.Municipality, cancellationToken).ConfigureAwait(false);
        var department = municipality is not null
            ? await _geography.GetDepartmentAsync(municipality.DepartmentCode, cancellationToken).ConfigureAwait(false)
            : await _geography.GetDepartmentAsync(criteria.Department, cancellationToken).ConfigureAwait(false);
        criteria.Municipality = municipality?.Code;
        criteria.Department = department?.Code;

        double? lat = null, lng = null, radiusKm = null;
        var geoIgnored = false;
        if (criteria.Lat is { } la && criteria.Lng is { } lo)
        {
            if (GeoPoint.IsInColombia(la, lo))
            {
                lat = la;
                lng = lo;
                radiusKm = NormalizeRadius(criteria.RadiusKm);
                criteria.RadiusKm = radiusKm;
            }
            else
            {
                geoIgnored = true;
                criteria.Lat = criteria.Lng = criteria.RadiusKm = null;
            }
        }

        var sort = criteria.Sort;
        if (!Enum.IsDefined(sort) || (sort == SearchSort.Distance && lat is null))
        {
            sort = SearchSort.Relevance;
        }

        criteria.Sort = sort;
        criteria.MinRating = criteria.MinRating is >= 1 and <= 5 ? criteria.MinRating : null;

        var localNow = _clock.ColombiaNow();
        var baseQuery = new SearchQuery(
            criteria.Query, categoryIds, department?.Code, municipality?.Code, criteria.OpenNow, criteria.VerifiedOnly, criteria.MinRating,
            sort, lat, lng, radiusKm * 1000, [], page, pageSize, _clock.UtcNow,
            DateOnly.FromDateTime(localNow), TimeOnly.FromDateTime(localNow), localNow.DayOfWeek,
            criteria.Kind is { } k && Enum.IsDefined(k) ? k : null);
        criteria.Kind = baseQuery.Kind;

        // Destacados: ámbito según el municipio filtrado o el más cercano al centro geográfico.
        var scopeMunicipality = municipality;
        if (scopeMunicipality is null && lat is not null && department is null)
        {
            scopeMunicipality = await _geography.FindNearestMunicipalityAsync(lat.Value, lng!.Value, cancellationToken).ConfigureAwait(false);
        }

        var scope = new FeaturedScopeFilter(scopeMunicipality?.Code, scopeMunicipality?.DepartmentCode ?? department?.Code);
        var featuredData = page == 1
            ? await _repository.GetFeaturedAsync(baseQuery, scope, FeaturedSlots, cancellationToken).ConfigureAwait(false)
            : [];

        var results = await _repository.SearchAsync(baseQuery with { ExcludeIds = featuredData.Select(f => f.Id).ToList() }, cancellationToken).ConfigureAwait(false);
        var allIds = results.Items.Select(i => i.Id).Concat(featuredData.Select(f => f.Id)).ToList();
        var schedules = await _repository.GetSchedulesAsync(allIds, baseQuery.LocalDate.AddDays(-1), cancellationToken).ConfigureAwait(false);

        var items = results.Items.Select(i => ToCard(i, schedules, localNow, false)).ToList();
        var featured = featuredData.Select(i => ToCard(i, schedules, localNow, true)).ToList();
        return new SearchResultDto(new PagedResult<BusinessCardDto>(items, results.Page, results.PageSize, results.TotalCount), featured, category, department, municipality, radiusKm, geoIgnored, criteria);
    }

    /// <inheritdoc />
    public async Task<HomeDto> GetHomeAsync(CancellationToken cancellationToken = default) =>
        (await _cache.GetOrCreateAsync("directory:home", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = HomeCacheDuration;
            return BuildHomeAsync(cancellationToken);
        }).ConfigureAwait(false))!;

    /// <inheritdoc />
    public async Task<LocalPicksDto?> GetLocalPicksAsync(string? municipalityCode, CancellationToken cancellationToken = default)
    {
        var municipality = await _geography.GetMunicipalityAsync(municipalityCode, cancellationToken).ConfigureAwait(false);
        if (municipality is null)
        {
            return null;
        }

        return await _cache.GetOrCreateAsync($"directory:local-picks:{municipality.Code}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = HomeCacheDuration;
            var local = await BuildLocalPicksAsync(municipality.Code, null, cancellationToken).ConfigureAwait(false);
            if (local.TopRated.Count + local.Places.Count >= 3)
            {
                return local with { CityName = municipality.Name, AreaName = municipality.Name };
            }

            // Ciudad con poca oferta todavía: se completa con su departamento.
            var department = await _geography.GetDepartmentAsync(municipality.DepartmentCode, cancellationToken).ConfigureAwait(false);
            var wide = await BuildLocalPicksAsync(null, municipality.DepartmentCode, cancellationToken).ConfigureAwait(false);
            return wide with { CityName = municipality.Name, AreaName = department?.Name ?? municipality.Name, IsDepartmentFallback = true };
        }).ConfigureAwait(false);
    }

    private async Task<LocalPicksDto> BuildLocalPicksAsync(string? municipalityCode, string? departmentCode, CancellationToken cancellationToken)
    {
        var localNow = _clock.ColombiaNow();
        var query = new SearchQuery(null, null, departmentCode, municipalityCode, false, false, null, SearchSort.Rating, null, null, null, [], 1, LocalPicksSize, _clock.UtcNow,
            DateOnly.FromDateTime(localNow), TimeOnly.FromDateTime(localNow), localNow.DayOfWeek, ListingKind.Business);
        var topRated = await _repository.SearchAsync(query, cancellationToken).ConfigureAwait(false);
        var openNow = await _repository.SearchAsync(query with { OpenNow = true, Sort = SearchSort.Relevance }, cancellationToken).ConfigureAwait(false);
        var places = await _repository.SearchAsync(query with { Kind = ListingKind.Place, PageSize = 4 }, cancellationToken).ConfigureAwait(false);
        var ids = topRated.Items.Concat(openNow.Items).Concat(places.Items).Select(i => i.Id).Distinct().ToList();
        var schedules = await _repository.GetSchedulesAsync(ids, query.LocalDate.AddDays(-1), cancellationToken).ConfigureAwait(false);
        BusinessCardDto Card(BusinessCardData d) => ToCard(d, schedules, localNow, false);
        return new LocalPicksDto(municipalityCode ?? departmentCode ?? string.Empty, string.Empty, string.Empty, false,
            topRated.Items.Select(Card).ToList(), openNow.Items.Select(Card).ToList(), places.Items.Select(Card).ToList());
    }

    /// <inheritdoc />
    public async Task<NearbyGroupsDto> GetNearbyGroupsAsync(double latitude, double longitude, Guid excludeId, int businesses, int places, CancellationToken cancellationToken = default)
    {
        if (!GeoPoint.IsInColombia(latitude, longitude))
        {
            return new NearbyGroupsDto([], []);
        }

        var localNow = _clock.ColombiaNow();
        var businessCards = businesses <= 0 ? [] : await _repository.GetNearbyAsync(latitude, longitude, excludeId, ListingKind.Business, NearbyRadiusMeters, Math.Clamp(businesses, 1, 12), cancellationToken).ConfigureAwait(false);
        var placeCards = places <= 0 ? [] : await _repository.GetNearbyAsync(latitude, longitude, excludeId, ListingKind.Place, NearbyRadiusMeters, Math.Clamp(places, 1, 12), cancellationToken).ConfigureAwait(false);
        var schedules = await _repository.GetSchedulesAsync(businessCards.Concat(placeCards).Select(c => c.Id).ToList(), DateOnly.FromDateTime(localNow).AddDays(-1), cancellationToken).ConfigureAwait(false);
        return new NearbyGroupsDto(
            businessCards.Select(c => ToCard(c, schedules, localNow, false)).ToList(),
            placeCards.Select(c => ToCard(c, schedules, localNow, false)).ToList());
    }

    private async Task<HomeDto> BuildHomeAsync(CancellationToken cancellationToken)
    {
        var localNow = _clock.ColombiaNow();
        var query = new SearchQuery(null, null, null, null, false, false, null, SearchSort.Rating, null, null, null, [], 1, 8, _clock.UtcNow,
            DateOnly.FromDateTime(localNow), TimeOnly.FromDateTime(localNow), localNow.DayOfWeek);
        var featured = await _repository.GetFeaturedAsync(query, new FeaturedScopeFilter(null, null), 6, cancellationToken).ConfigureAwait(false);
        var topRated = await _repository.SearchAsync(query with { MinRating = 4 }, cancellationToken).ConfigureAwait(false);
        var newest = await _repository.SearchAsync(query with { Sort = SearchSort.Newest, Kind = ListingKind.Business }, cancellationToken).ConfigureAwait(false);
        var places = await _repository.SearchAsync(query with { Kind = ListingKind.Place, PageSize = 4 }, cancellationToken).ConfigureAwait(false);
        var ids = featured.Select(f => f.Id).Concat(topRated.Items.Select(i => i.Id)).Concat(newest.Items.Select(i => i.Id))
            .Concat(places.Items.Select(i => i.Id)).Distinct().ToList();
        var schedules = await _repository.GetSchedulesAsync(ids, query.LocalDate.AddDays(-1), cancellationToken).ConfigureAwait(false);

        return new HomeDto(
            await _categories.GetActiveTreeAsync(cancellationToken).ConfigureAwait(false),
            await _categories.GetPublishedCountsAsync(cancellationToken).ConfigureAwait(false),
            featured.Select(i => ToCard(i, schedules, localNow, true)).ToList(),
            topRated.Items.Select(i => ToCard(i, schedules, localNow, false)).ToList(),
            newest.Items.Select(i => ToCard(i, schedules, localNow, false)).ToList(),
            await _repository.CountPublishedAsync(cancellationToken).ConfigureAwait(false),
            places.Items.Select(i => ToCard(i, schedules, localNow, false)).ToList());
    }

    /// <inheritdoc />
    public async Task<DetailLookup> GetDetailAsync(string slug, Guid? viewerId, bool viewerIsAdmin, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug) || slug.Length > 120)
        {
            return new DetailLookup(null, null);
        }

        var data = await _repository.GetDetailAsync(slug, cancellationToken).ConfigureAwait(false);
        if (data is null)
        {
            var redirect = await _repository.FindRedirectPathAsync(slug, cancellationToken).ConfigureAwait(false);
            return new DetailLookup(null, redirect);
        }

        var isOwner = viewerId is not null && data.OwnerId == viewerId;
        var visible = data.Status == BusinessStatus.Published;
        if (!visible && !isOwner && !viewerIsAdmin)
        {
            return new DetailLookup(null, null);
        }

        var localNow = _clock.ColombiaNow();
        var today = DateOnly.FromDateTime(localNow);
        var limits = (await _planLimits.GetForBusinessAsync(data.Id, cancellationToken).ConfigureAwait(false)).ForListing(data.Kind);
        var maxProductImages = data.IsPlace ? 0 : limits.MaxProductImages;
        data = data with
        {
            Services = data.Services.Select(s => s with
            {
                Images = s.Images.Take(maxProductImages).Select(i => i with { Url = _storage.GetPublicUrl(i.Url) }).ToList()
            }).ToList()
        };
        return new DetailLookup(new BusinessDetailDto(
            data,
            StoragePaths.Url(_storage, data.LogoKey),
            StoragePaths.Url(_storage, data.CoverKey),
            data.Gallery.Select(g => g with { Url = _storage.GetPublicUrl(g.Url) }).ToList(),
            OpeningHours.GetState(data.Hours, data.Exceptions, localNow),
            data.Exceptions.Where(e => e.Date >= today && e.Date <= today.AddDays(30)).OrderBy(e => e.Date).ToList(),
            isOwner,
            isOwner || viewerIsAdmin,
            visible)
        {
            GalleryLayout = GalleryLayouts.Effective(data.GalleryLayout, limits.GalleryLayouts),
            // Los lugares de interés son editoriales (no tienen plan): sus reseñas siempre admiten fotos.
            ReviewPhotosEnabled = data.IsPlace || limits.AllowsReviewPhotos,
            SearchEngineVisibility = data.IsPlace || limits.SearchEngineVisibility,
            PlanName = limits.PlanName,
            Menu = MenuGrouping.BuildSections(data.Services, data.IsPlace || limits.MaxProductCategories <= 0 ? [] : data.ServiceCategories)
        }, null);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BusinessCardDto>> GetCardsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var localNow = _clock.ColombiaNow();
        var cards = await _repository.GetCardsAsync(ids, cancellationToken).ConfigureAwait(false);
        var schedules = await _repository.GetSchedulesAsync(ids, DateOnly.FromDateTime(localNow).AddDays(-1), cancellationToken).ConfigureAwait(false);
        var order = ids.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
        return cards.OrderBy(c => order.GetValueOrDefault(c.Id)).Select(c => ToCard(c, schedules, localNow, false)).ToList();
    }

    /// <summary>Ajusta el radio al valor permitido más cercano.</summary>
    /// <param name="requested">Valor solicitado.</param>
    /// <returns>El valor calculado.</returns>
    public static double NormalizeRadius(double? requested)
    {
        if (requested is not { } r || r <= 0)
        {
            return DefaultRadiusKm;
        }

        return AllowedRadiiKm.OrderBy(a => Math.Abs(a - r)).First();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BusinessCardDto>> GetNearbyAsync(double latitude, double longitude, Guid excludeId, ListingKind? kind, int take, CancellationToken cancellationToken = default)
    {
        if (!GeoPoint.IsInColombia(latitude, longitude))
        {
            return [];
        }

        var localNow = _clock.ColombiaNow();
        var cards = await _repository.GetNearbyAsync(latitude, longitude, excludeId, kind, NearbyRadiusMeters, Math.Clamp(take, 1, 12), cancellationToken).ConfigureAwait(false);
        var schedules = await _repository.GetSchedulesAsync(cards.Select(c => c.Id).ToList(), DateOnly.FromDateTime(localNow).AddDays(-1), cancellationToken).ConfigureAwait(false);
        return cards.Select(c => ToCard(c, schedules, localNow, false)).ToList();
    }

    private BusinessCardDto ToCard(BusinessCardData d, IReadOnlyDictionary<Guid, ScheduleData> schedules, DateTime localNow, bool featured)
    {
        var hasSchedule = schedules.TryGetValue(d.Id, out var s);
        var state = hasSchedule ? OpeningHours.GetState(s!.Weekly, s.Exceptions, localNow) : OpenState.Unknown;
        var change = hasSchedule ? OpeningHours.GetNextChange(s!.Weekly, s.Exceptions, localNow) : null;
        // Si el próximo cambio no concuerda con el estado (p. ej., excepción del día), se muestra solo el estado.
        if (change is { } c && c.Closes != (state == OpenState.Open))
        {
            change = null;
        }

        var extras = d.Extras ?? CardExtras.Empty;
        var cover = StoragePaths.Url(_storage, d.CoverKey);
        var photos = new List<string>(BusinessCardDto.MaxCardPhotos);
        if (cover is not null)
        {
            photos.Add(cover);
        }

        photos.AddRange(extras.GalleryKeys.Select(_storage.GetPublicUrl).Where(u => u != cover).Take(BusinessCardDto.MaxCardPhotos - photos.Count));

        return new BusinessCardDto(d.Id, d.Slug, d.Name, d.ShortDescription, d.CategoryName, d.MunicipalityName, d.DepartmentName, d.Address,
            d.Latitude, d.Longitude, d.RatingAverage, d.ReviewCount, d.IsVerified,
            StoragePaths.Url(_storage, d.LogoKey), cover, d.DistanceMeters, state, featured, d.Kind, d.PlaceType)
        {
            PhotoUrls = photos,
            NextChange = change,
            Extras = extras,
            IsNew = extras.PublishedAt is { } published && _clock.UtcNow - published < TimeSpan.FromDays(BusinessCardDto.NewForDays)
        };
    }
}
