using LocalBusinessDirectory.Application.Common;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Infrastructure.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LocalBusinessDirectory.Infrastructure.Persistence;

/// <summary>Semilla idempotente: geografía DIVIPOLA, categorías, planes y ofertas de destacados.</summary>
/// <param name="db">Contexto de base de datos.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class DatabaseSeeder(AppDbContext db, IClock clock, ILogger<DatabaseSeeder> logger) : IDatabaseSeeder
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly ILogger<DatabaseSeeder> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedGeographyAsync(cancellationToken).ConfigureAwait(false);
        await SeedCategoriesAsync(cancellationToken).ConfigureAwait(false);
        await SeedPlansAsync(cancellationToken).ConfigureAwait(false);
        await SeedFeaturedOffersAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Lugares de interés de ejemplo (solo entornos con <c>Database:SeedSamplePlaces</c>). Contenido editorial verificable,
    /// sin horarios ni tarifas inventadas: esos datos los completa un administrador desde la ficha.
    /// </summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    public async Task SeedSamplePlacesAsync(CancellationToken cancellationToken = default)
    {
        const string cartagena = "13001";
        var municipality = await _db.Municipalities.AsNoTracking().FirstOrDefaultAsync(m => m.Code == cartagena, cancellationToken).ConfigureAwait(false);
        if (municipality is null)
        {
            return;
        }

        var categories = await _db.Categories.AsNoTracking().ToDictionaryAsync(c => c.Slug, cancellationToken).ConfigureAwait(false);
        var samples = new[]
        {
            new
            {
                Name = "Castillo de San Felipe de Barajas",
                Category = "monumentos-y-sitios-historicos",
                Short = "Fortaleza colonial española en el cerro de San Lázaro, una de las obras de ingeniería militar más importantes de América.",
                Description = "El Castillo de San Felipe de Barajas domina la entrada terrestre a la ciudad desde el cerro de San Lázaro. Sus murallas, rampas, baterías y galerías subterráneas lo convierten en uno de los atractivos más visitados de Cartagena de Indias.",
                Address = "Cerro de San Lázaro, avenida Pedro de Heredia",
                Lat = 10.42255,
                Lng = -75.53925,
                Profile = new PlaceProfile
                {
                    Type = PlaceType.HistoricSite,
                    History = "La construcción comenzó en 1536 como un pequeño fuerte y fue ampliada en varias etapas durante los siglos XVII y XVIII, cuando el ingeniero militar Antonio de Arévalo le dio su forma actual, con baterías escalonadas y túneles.\n\nSu nombre rinde homenaje al rey Felipe IV de España. La fortaleza resistió el asedio británico de 1741, dirigido por el almirante Edward Vernon, durante la defensa de Cartagena encabezada por Blas de Lezo.\n\nForma parte del conjunto «Puerto, fortalezas y conjunto monumental de Cartagena», declarado Patrimonio de la Humanidad por la UNESCO en 1984.",
                    VisitorInfo = "Usa calzado cómodo: el recorrido incluye rampas, escaleras y túneles. Lleva agua, protector solar y sombrero, porque en las horas de más sol el calor es intenso. Consulta horarios y tarifas vigentes antes de tu visita.",
                    Admission = "Con costo. Consulta las tarifas vigentes en la taquilla.",
                    SuggestedDuration = "1,5 a 2 horas",
                    BestTimeToVisit = "Temprano en la mañana o al final de la tarde",
                    Accessibility = "El recorrido tiene rampas empinadas, escaleras y túneles estrechos; el acceso para personas con movilidad reducida es limitado.",
                    Features = new List<string> { "Túneles y galerías", "Vista panorámica de la ciudad", "Recorrido a pie", "Guías turísticos", "Patrimonio de la Humanidad" },
                    SeoTitle = "Castillo de San Felipe de Barajas, Cartagena: historia y visita",
                    SeoDescription = "Historia, recomendaciones para la visita, cómo llegar y reseñas del Castillo de San Felipe de Barajas, la gran fortaleza colonial de Cartagena."
                }
            },
            new
            {
                Name = "Torre del Reloj",
                Category = "monumentos-y-sitios-historicos",
                Short = "Puerta principal del Centro Histórico amurallado de Cartagena y uno de sus símbolos más reconocidos.",
                Description = "La Torre del Reloj marca el acceso principal a la ciudad amurallada desde Getsemaní y el Camellón de los Mártires. Es punto de encuentro y de partida para recorrer a pie el Centro Histórico.",
                Address = "Plaza de los Coches, Centro Histórico",
                Lat = 10.42278,
                Lng = -75.54917,
                Profile = new PlaceProfile
                {
                    Type = PlaceType.Landmark,
                    VisitorInfo = "Es un espacio público y de mucho tránsito. Muy recomendable al atardecer y en la noche, cuando la torre y las plazas cercanas están iluminadas.",
                    Admission = "Acceso libre al espacio público.",
                    SuggestedDuration = "15 a 30 minutos",
                    BestTimeToVisit = "Al atardecer",
                    Features = new List<string> { "Acceso libre", "Fotografía", "Punto de encuentro", "Inicio de recorridos a pie" },
                    SeoDescription = "Torre del Reloj de Cartagena: la puerta principal de la ciudad amurallada. Cómo llegar, recomendaciones y lugares cercanos."
                }
            }
        };

        var now = _clock.UtcNow;
        foreach (var sample in samples)
        {
            var slug = TextUtils.Slugify($"{sample.Name} {municipality.Name}", 90);
            if (!categories.TryGetValue(sample.Category, out var category) || await _db.Businesses.IgnoreQueryFilters().AnyAsync(b => b.Slug == slug, cancellationToken).ConfigureAwait(false))
            {
                continue;
            }

            var business = new Business
            {
                Kind = ListingKind.Place,
                Name = sample.Name,
                NormalizedName = TextUtils.NormalizeForComparison(sample.Name),
                Slug = slug,
                ShortDescription = sample.Short,
                Description = sample.Description,
                PrimaryCategoryId = category.Id,
                MunicipalityCode = municipality.Code,
                Address = sample.Address,
                Location = GeoPoint.Create(sample.Lat, sample.Lng),
                Place = sample.Profile,
                SearchKeywords = string.Join(' ', sample.Profile.Features.Prepend(category.Name).Append("lugar de interés turismo")),
                CreatedAt = now,
                UpdatedAt = now
            };
            business.Publish(now);
            _db.Businesses.Add(business);
            _logger.LogInformation(LogMessages.LugarDeInteresDeEjemploCreado, sample.Name);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private sealed class DivipolaRow
    {
        [JsonPropertyName("cod_dpto")] public string DepartmentCode { get; set; } = string.Empty;
        [JsonPropertyName("dpto")] public string DepartmentName { get; set; } = string.Empty;
        [JsonPropertyName("cod_mpio")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("nom_mpio")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("tipo_municipio")] public string Kind { get; set; } = string.Empty;
        [JsonPropertyName("longitud")] public string Longitude { get; set; } = string.Empty;
        [JsonPropertyName("latitud")] public string Latitude { get; set; } = string.Empty;
    }

    private async Task SeedGeographyAsync(CancellationToken cancellationToken)
    {
        var existingMunicipalities = await _db.Municipalities.Select(m => m.Code).ToHashSetAsync(cancellationToken).ConfigureAwait(false);
        if (existingMunicipalities.Count >= 1122)
        {
            return;
        }

        await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("divipola.json")
                                 ?? throw new InvalidOperationException(ErrorMessages.NoSeEncontroElRecursoDivipolaJson);
        var rows = await JsonSerializer.DeserializeAsync<List<DivipolaRow>>(stream, cancellationToken: cancellationToken).ConfigureAwait(false) ?? [];
        static double Parse(string value) => double.Parse(value.Replace(',', '.'), CultureInfo.InvariantCulture);

        var existingDepartments = await _db.Departments.Select(d => d.Code).ToHashSetAsync(cancellationToken).ConfigureAwait(false);
        foreach (var group in rows.GroupBy(r => r.DepartmentCode).OrderBy(g => g.Key))
        {
            if (existingDepartments.Contains(group.Key))
            {
                continue;
            }

            var capital = group.FirstOrDefault(r => r.Code == group.Key + "001");
            var lat = capital is not null ? Parse(capital.Latitude) : group.Average(r => Parse(r.Latitude));
            var lng = capital is not null ? Parse(capital.Longitude) : group.Average(r => Parse(r.Longitude));
            var name = TextUtils.ToSpanishTitleCase(group.First().DepartmentName);
            _db.Departments.Add(new Department
            {
                Code = group.Key,
                Name = name,
                Slug = TextUtils.Slugify(name),
                Location = GeoPoint.Create(lat, lng)
            });
        }

        foreach (var group in rows.Where(r => !existingMunicipalities.Contains(r.Code)).GroupBy(r => r.DepartmentCode))
        {
            var usedSlugs = new HashSet<string>(await _db.Municipalities.Where(m => m.DepartmentCode == group.Key).Select(m => m.Slug).ToListAsync(cancellationToken).ConfigureAwait(false));
            foreach (var row in group.OrderBy(r => r.Code))
            {
                var name = TextUtils.ToSpanishTitleCase(row.Name);
                var slug = TextUtils.Slugify(name);
                if (!usedSlugs.Add(slug))
                {
                    slug = $"{slug}-{row.Code}";
                    usedSlugs.Add(slug);
                }

                _db.Municipalities.Add(new Municipality
                {
                    Code = row.Code,
                    DepartmentCode = row.DepartmentCode,
                    Name = name,
                    Slug = slug,
                    Kind = row.Kind,
                    Location = GeoPoint.Create(Parse(row.Latitude), Parse(row.Longitude))
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(LogMessages.GeografiaDIVIPOLACargadaMunicipios, rows.Count);
    }

    private static readonly (string Name, string Icon, string[] Children)[] Categories =
    [
        ("Restaurantes y comida", "utensils", ["Restaurantes", "Cafeterías y panaderías", "Comidas rápidas", "Bares y discotecas", "Heladerías y postres",
            "Comida para llevar", "Domicilios", "Lugares de moda", "Restaurantes nuevos", "Desayunos y brunch", "Almuerzos", "Cenas",
            "Pizzerías", "Comida china", "Comida mexicana", "Comida italiana", "Food trucks", "Bares deportivos y pubs"]),
        ("Salud", "heart", ["Médicos y clínicas", "Odontología", "Farmacias y droguerías", "Ópticas", "Psicología y terapias"]),
        ("Belleza y cuidado personal", "sparkles", ["Peluquerías y barberías", "Spa y estética", "Uñas y manicura"]),
        ("Hogar y construcción", "home", ["Ferreterías", "Plomería y electricidad", "Muebles y decoración", "Materiales de construcción"]),
        ("Automotor", "car", ["Talleres mecánicos", "Lavaderos de autos", "Repuestos y accesorios", "Concesionarios"]),
        ("Educación", "academic", ["Colegios", "Institutos y academias", "Idiomas", "Universidades"]),
        ("Tecnología", "computer", ["Reparación de celulares y computadores", "Tiendas de tecnología", "Desarrollo de software"]),
        ("Turismo y hospedaje", "globe", ["Hoteles", "Hostales", "Agencias de viajes", "Tours y actividades"]),
        ("Servicios profesionales", "briefcase", ["Abogados", "Contadores", "Inmobiliarias", "Publicidad y diseño"]),
        ("Comercio", "shopping", ["Supermercados y tiendas", "Ropa y calzado", "Papelerías", "Joyerías y relojerías"]),
        ("Mascotas", "paw", ["Veterinarias", "Tiendas para mascotas", "Peluquería canina"]),
        ("Deportes y bienestar", "bolt", ["Gimnasios", "Tiendas deportivas", "Yoga y pilates"]),
        ("Eventos y entretenimiento", "music", ["Salones de eventos", "Fotografía y video", "Música en vivo"]),
        ("Servicios generales", "wrench", ["Lavanderías", "Cerrajerías", "Mudanzas y transporte", "Limpieza y aseo"]),
        ("Lugares de interés", "landmark", ["Monumentos y sitios históricos", "Museos", "Parques y plazas", "Playas", "Naturaleza y miradores", "Iglesias y templos", "Espacios culturales"])
    ];

    private async Task SeedCategoriesAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.Categories.ToDictionaryAsync(c => c.Slug, cancellationToken).ConfigureAwait(false);
        var order = 0;
        foreach (var (name, icon, children) in Categories)
        {
            order += 10;
            var slug = TextUtils.Slugify(name);
            if (!existing.TryGetValue(slug, out var parent))
            {
                parent = new Category { Name = name, Slug = slug, Icon = icon, SortOrder = order };
                _db.Categories.Add(parent);
                existing[slug] = parent;
            }

            var childOrder = 0;
            foreach (var child in children)
            {
                childOrder += 10;
                var childSlug = TextUtils.Slugify(child);
                if (existing.ContainsKey(childSlug))
                {
                    continue;
                }

                var category = new Category { Name = child, Slug = childSlug, Icon = icon, SortOrder = childOrder, Parent = parent };
                _db.Categories.Add(category);
                existing[childSlug] = category;
            }
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedPlansAsync(CancellationToken cancellationToken)
    {
        var plans = new[]
        {
            new SubscriptionPlan { Code = "gratis", Name = "Gratis", Description = "Ficha básica con fotos y servicios limitados.", MonthlyPriceCop = 0, MaxGalleryPhotos = 5, MaxServices = 5, IncludesAnalytics = false, SearchBoost = 0, MaxProductImages = 0, AllowsReviewPhotos = false, GalleryLayouts = 1, MaxProductCategories = 0, SearchEngineVisibility = false, IsDefault = true, SortOrder = 1 },
            new SubscriptionPlan { Code = "profesional", Name = "Profesional", Description = "Más fotos y servicios, estadísticas diarias e impulso en búsquedas.", MonthlyPriceCop = 49_900, MaxGalleryPhotos = 20, MaxServices = 30, IncludesAnalytics = true, SearchBoost = 1, MaxProductImages = 1, AllowsReviewPhotos = true, GalleryLayouts = 2, MaxProductCategories = 15, SearchEngineVisibility = true, SortOrder = 2 },
            new SubscriptionPlan { Code = "premium", Name = "Premium", Description = "Máxima visibilidad: galería amplia, estadísticas avanzadas e impulso doble.", MonthlyPriceCop = 99_900, MaxGalleryPhotos = 50, MaxServices = 100, IncludesAnalytics = true, SearchBoost = 2, MaxProductImages = 5, AllowsReviewPhotos = true, GalleryLayouts = 4, MaxProductCategories = 50, SearchEngineVisibility = true, SortOrder = 3 }
        };
        var codes = await _db.SubscriptionPlans.Select(p => p.Code).ToHashSetAsync(cancellationToken).ConfigureAwait(false);
        foreach (var plan in plans.Where(p => !codes.Contains(p.Code)))
        {
            _db.SubscriptionPlans.Add(plan);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedFeaturedOffersAsync(CancellationToken cancellationToken)
    {
        if (await _db.FeaturedOffers.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        _db.FeaturedOffers.AddRange(
            new FeaturedOffer { Name = "Destacado municipal 7 días", Scope = FeaturedScope.Municipality, DurationDays = 7, PriceCop = 19_900 },
            new FeaturedOffer { Name = "Destacado municipal 30 días", Scope = FeaturedScope.Municipality, DurationDays = 30, PriceCop = 59_900 },
            new FeaturedOffer { Name = "Destacado departamental 30 días", Scope = FeaturedScope.Department, DurationDays = 30, PriceCop = 149_900 },
            new FeaturedOffer { Name = "Destacado nacional 30 días", Scope = FeaturedScope.National, DurationDays = 30, PriceCop = 399_900 });
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
