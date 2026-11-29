using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Geography;
using Microsoft.Extensions.Caching.Memory;

namespace LocalBusinessDirectory.Application.Directory;

public interface IDirectoryService
{
    Task<SearchResultDto> SearchAsync(SearchCriteria criteria, CancellationToken cancellationToken = default);
    Task<HomeDto> GetHomeAsync(CancellationToken cancellationToken = default);
    Task<DetailLookup> GetDetailAsync(string slug, Guid? viewerId, bool viewerIsAdmin, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusinessCardDto>> GetCardsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Recomendaciones para la ciudad del visitante (mejor calificados, abiertos ahora y lugares para visitar).</summary>
    Task<LocalPicksDto?> GetLocalPicksAsync(string? municipalityCode, CancellationToken cancellationToken = default);

    /// <summary>Negocios y lugares de interés alrededor de una ficha.</summary>
    Task<NearbyGroupsDto> GetNearbyGroupsAsync(double latitude, double longitude, Guid excludeId, int businesses, int places, CancellationToken cancellationToken = default);

    /// <summary>Fichas publicadas cercanas a un punto (lugares relacionados, negocios alrededor de un atractivo).</summary>
    Task<IReadOnlyList<BusinessCardDto>> GetNearbyAsync(double latitude, double longitude, Guid excludeId, ListingKind? kind, int take, CancellationToken cancellationToken = default);
}

public sealed class DirectoryService(
    IDirectoryRepository repository,
    ICategoryService categories,
    IGeographyService geography,
    IFileStorage storage,
    IPlanLimitService planLimits,
    IMemoryCache cache,
    IClock clock) : IDirectoryService
{
    /// <summary>
    /// La portada y las recomendaciones por ciudad son iguales para todos los visitantes: se guardan unos minutos en
    /// memoria. Así la página más visitada no consulta la base de datos en cada visita (antes: 11-12 consultas).
    /// </summary>
    public static readonly TimeSpan HomeCacheDuration = TimeSpan.FromMinutes(2);
    public const int LocalPicksSize = 8;

    public static readonly int[] AllowedRadiiKm = [1, 2, 5, 10, 25, 50];
    public const int DefaultRadiusKm = 5;
    public const int MaxQueryLength = 100;
    public const int FeaturedSlots = 3;
    public const double NearbyRadiusMeters = 3000;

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
            category = await categories.GetActiveBySlugAsync(criteria.Category, cancellationToken);
            categoryIds = category is null ? [-1] : await categories.GetSelfAndDescendantIdsAsync(category.Id, cancellationToken);
        }

        var municipality = await geography.GetMunicipalityAsync(criteria.Municipality, cancellationToken);
        var department = municipality is not null
            ? await geography.GetDepartmentAsync(municipality.DepartmentCode, cancellationToken)
            : await geography.GetDepartmentAsync(criteria.Department, cancellationToken);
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

        var localNow = clock.ColombiaNow();
        var baseQuery = new SearchQuery(
            criteria.Query, categoryIds, department?.Code, municipality?.Code, criteria.OpenNow, criteria.VerifiedOnly, criteria.MinRating,
            sort, lat, lng, radiusKm * 1000, [], page, pageSize, clock.UtcNow,
            DateOnly.FromDateTime(localNow), TimeOnly.FromDateTime(localNow), localNow.DayOfWeek,
            criteria.Kind is { } k && Enum.IsDefined(k) ? k : null);
        criteria.Kind = baseQuery.Kind;

        // Destacados: ámbito según el municipio filtrado o el más cercano al centro geográfico.
        var scopeMunicipality = municipality;
        if (scopeMunicipality is null && lat is not null && department is null)
        {
            scopeMunicipality = await geography.FindNearestMunicipalityAsync(lat.Value, lng!.Value, cancellationToken);
        }

        var scope = new FeaturedScopeFilter(scopeMunicipality?.Code, scopeMunicipality?.DepartmentCode ?? department?.Code);
        var featuredData = page == 1
            ? await repository.GetFeaturedAsync(baseQuery, scope, FeaturedSlots, cancellationToken)
            : [];

        var results = await repository.SearchAsync(baseQuery with { ExcludeIds = featuredData.Select(f => f.Id).ToList() }, cancellationToken);
        var allIds = results.Items.Select(i => i.Id).Concat(featuredData.Select(f => f.Id)).ToList();
        var schedules = await repository.GetSchedulesAsync(allIds, baseQuery.LocalDate.AddDays(-1), cancellationToken);

        var items = results.Items.Select(i => ToCard(i, schedules, localNow, false)).ToList();
        var featured = featuredData.Select(i => ToCard(i, schedules, localNow, true)).ToList();
        return new SearchResultDto(new PagedResult<BusinessCardDto>(items, results.Page, results.PageSize, results.TotalCount), featured, category, department, municipality, radiusKm, geoIgnored, criteria);
    }

    public async Task<HomeDto> GetHomeAsync(CancellationToken cancellationToken = default) =>
        (await cache.GetOrCreateAsync("directory:home", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = HomeCacheDuration;
            return BuildHomeAsync(cancellationToken);
        }))!;

    public async Task<LocalPicksDto?> GetLocalPicksAsync(string? municipalityCode, CancellationToken cancellationToken = default)
    {
        var municipality = await geography.GetMunicipalityAsync(municipalityCode, cancellationToken);
        if (municipality is null)
        {
            return null;
        }

        return await cache.GetOrCreateAsync($"directory:local-picks:{municipality.Code}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = HomeCacheDuration;
            var local = await BuildLocalPicksAsync(municipality.Code, null, cancellationToken);
            if (local.TopRated.Count + local.Places.Count >= 3)
            {
                return local with { CityName = municipality.Name, AreaName = municipality.Name };
            }

            // Ciudad con poca oferta todavía: se completa con su departamento.
            var department = await geography.GetDepartmentAsync(municipality.DepartmentCode, cancellationToken);
            var wide = await BuildLocalPicksAsync(null, municipality.DepartmentCode, cancellationToken);
            return wide with { CityName = municipality.Name, AreaName = department?.Name ?? municipality.Name, IsDepartmentFallback = true };
        });
    }

    private async Task<LocalPicksDto> BuildLocalPicksAsync(string? municipalityCode, string? departmentCode, CancellationToken cancellationToken)
    {
        var localNow = clock.ColombiaNow();
        var query = new SearchQuery(null, null, departmentCode, municipalityCode, false, false, null, SearchSort.Rating, null, null, null, [], 1, LocalPicksSize, clock.UtcNow,
            DateOnly.FromDateTime(localNow), TimeOnly.FromDateTime(localNow), localNow.DayOfWeek, ListingKind.Business);
        var topRated = await repository.SearchAsync(query, cancellationToken);
        var openNow = await repository.SearchAsync(query with { OpenNow = true, Sort = SearchSort.Relevance }, cancellationToken);
        var places = await repository.SearchAsync(query with { Kind = ListingKind.Place, PageSize = 4 }, cancellationToken);
        var ids = topRated.Items.Concat(openNow.Items).Concat(places.Items).Select(i => i.Id).Distinct().ToList();
        var schedules = await repository.GetSchedulesAsync(ids, query.LocalDate.AddDays(-1), cancellationToken);
        BusinessCardDto Card(BusinessCardData d) => ToCard(d, schedules, localNow, false);
        return new LocalPicksDto(municipalityCode ?? departmentCode ?? string.Empty, string.Empty, string.Empty, false,
            topRated.Items.Select(Card).ToList(), openNow.Items.Select(Card).ToList(), places.Items.Select(Card).ToList());
    }

    public async Task<NearbyGroupsDto> GetNearbyGroupsAsync(double latitude, double longitude, Guid excludeId, int businesses, int places, CancellationToken cancellationToken = default)
    {
        if (!GeoPoint.IsInColombia(latitude, longitude))
        {
            return new NearbyGroupsDto([], []);
        }

        var localNow = clock.ColombiaNow();
        var businessCards = businesses <= 0 ? [] : await repository.GetNearbyAsync(latitude, longitude, excludeId, ListingKind.Business, NearbyRadiusMeters, Math.Clamp(businesses, 1, 12), cancellationToken);
        var placeCards = places <= 0 ? [] : await repository.GetNearbyAsync(latitude, longitude, excludeId, ListingKind.Place, NearbyRadiusMeters, Math.Clamp(places, 1, 12), cancellationToken);
        var schedules = await repository.GetSchedulesAsync(businessCards.Concat(placeCards).Select(c => c.Id).ToList(), DateOnly.FromDateTime(localNow).AddDays(-1), cancellationToken);
        return new NearbyGroupsDto(
            businessCards.Select(c => ToCard(c, schedules, localNow, false)).ToList(),
            placeCards.Select(c => ToCard(c, schedules, localNow, false)).ToList());
    }

    private async Task<HomeDto> BuildHomeAsync(CancellationToken cancellationToken)
    {
        var localNow = clock.ColombiaNow();
        var query = new SearchQuery(null, null, null, null, false, false, null, SearchSort.Rating, null, null, null, [], 1, 8, clock.UtcNow,
            DateOnly.FromDateTime(localNow), TimeOnly.FromDateTime(localNow), localNow.DayOfWeek);
        var featured = await repository.GetFeaturedAsync(query, new FeaturedScopeFilter(null, null), 6, cancellationToken);
        var topRated = await repository.SearchAsync(query with { MinRating = 4 }, cancellationToken);
        var newest = await repository.SearchAsync(query with { Sort = SearchSort.Newest, Kind = ListingKind.Business }, cancellationToken);
        var places = await repository.SearchAsync(query with { Kind = ListingKind.Place, PageSize = 4 }, cancellationToken);
        var ids = featured.Select(f => f.Id).Concat(topRated.Items.Select(i => i.Id)).Concat(newest.Items.Select(i => i.Id))
            .Concat(places.Items.Select(i => i.Id)).Distinct().ToList();
        var schedules = await repository.GetSchedulesAsync(ids, query.LocalDate.AddDays(-1), cancellationToken);

        return new HomeDto(
            await categories.GetActiveTreeAsync(cancellationToken),
            await categories.GetPublishedCountsAsync(cancellationToken),
            featured.Select(i => ToCard(i, schedules, localNow, true)).ToList(),
            topRated.Items.Select(i => ToCard(i, schedules, localNow, false)).ToList(),
            newest.Items.Select(i => ToCard(i, schedules, localNow, false)).ToList(),
            await repository.CountPublishedAsync(cancellationToken),
            places.Items.Select(i => ToCard(i, schedules, localNow, false)).ToList());
    }

    public async Task<DetailLookup> GetDetailAsync(string slug, Guid? viewerId, bool viewerIsAdmin, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug) || slug.Length > 120)
        {
            return new DetailLookup(null, null);
        }

        var data = await repository.GetDetailAsync(slug, cancellationToken);
        if (data is null)
        {
            var redirect = await repository.FindRedirectPathAsync(slug, cancellationToken);
            return new DetailLookup(null, redirect);
        }

        var isOwner = viewerId is not null && data.OwnerId == viewerId;
        var visible = data.Status == BusinessStatus.Published;
        if (!visible && !isOwner && !viewerIsAdmin)
        {
            return new DetailLookup(null, null);
        }

        var localNow = clock.ColombiaNow();
        var today = DateOnly.FromDateTime(localNow);
        var limits = (await planLimits.GetForBusinessAsync(data.Id, cancellationToken)).ForListing(data.Kind);
        var maxProductImages = data.IsPlace ? 0 : limits.MaxProductImages;
        data = data with
        {
            Services = data.Services.Select(s => s with
            {
                Images = s.Images.Take(maxProductImages).Select(i => i with { Url = storage.GetPublicUrl(i.Url) }).ToList()
            }).ToList()
        };
        return new DetailLookup(new BusinessDetailDto(
            data,
            StoragePaths.Url(storage, data.LogoKey),
            StoragePaths.Url(storage, data.CoverKey),
            data.Gallery.Select(g => g with { Url = storage.GetPublicUrl(g.Url) }).ToList(),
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

    public async Task<IReadOnlyList<BusinessCardDto>> GetCardsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var localNow = clock.ColombiaNow();
        var cards = await repository.GetCardsAsync(ids, cancellationToken);
        var schedules = await repository.GetSchedulesAsync(ids, DateOnly.FromDateTime(localNow).AddDays(-1), cancellationToken);
        var order = ids.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
        return cards.OrderBy(c => order.GetValueOrDefault(c.Id)).Select(c => ToCard(c, schedules, localNow, false)).ToList();
    }

    public static double NormalizeRadius(double? requested)
    {
        if (requested is not { } r || r <= 0)
        {
            return DefaultRadiusKm;
        }

        return AllowedRadiiKm.OrderBy(a => Math.Abs(a - r)).First();
    }

    public async Task<IReadOnlyList<BusinessCardDto>> GetNearbyAsync(double latitude, double longitude, Guid excludeId, ListingKind? kind, int take, CancellationToken cancellationToken = default)
    {
        if (!GeoPoint.IsInColombia(latitude, longitude))
        {
            return [];
        }

        var localNow = clock.ColombiaNow();
        var cards = await repository.GetNearbyAsync(latitude, longitude, excludeId, kind, NearbyRadiusMeters, Math.Clamp(take, 1, 12), cancellationToken);
        var schedules = await repository.GetSchedulesAsync(cards.Select(c => c.Id).ToList(), DateOnly.FromDateTime(localNow).AddDays(-1), cancellationToken);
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
        var cover = StoragePaths.Url(storage, d.CoverKey);
        var photos = new List<string>(BusinessCardDto.MaxCardPhotos);
        if (cover is not null)
        {
            photos.Add(cover);
        }

        photos.AddRange(extras.GalleryKeys.Select(storage.GetPublicUrl).Where(u => u != cover).Take(BusinessCardDto.MaxCardPhotos - photos.Count));

        return new BusinessCardDto(d.Id, d.Slug, d.Name, d.ShortDescription, d.CategoryName, d.MunicipalityName, d.DepartmentName, d.Address,
            d.Latitude, d.Longitude, d.RatingAverage, d.ReviewCount, d.IsVerified,
            StoragePaths.Url(storage, d.LogoKey), cover, d.DistanceMeters, state, featured, d.Kind, d.PlaceType)
        {
            PhotoUrls = photos,
            NextChange = change,
            Extras = extras,
            IsNew = extras.PublishedAt is { } published && clock.UtcNow - published < TimeSpan.FromDays(BusinessCardDto.NewForDays)
        };
    }
}
