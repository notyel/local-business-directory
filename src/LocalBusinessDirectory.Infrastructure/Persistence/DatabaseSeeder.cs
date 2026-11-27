using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Monetization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LocalBusinessDirectory.Infrastructure.Persistence;

/// <summary>Semilla idempotente: geografía DIVIPOLA, categorías, planes y ofertas de destacados.</summary>
public sealed class DatabaseSeeder(AppDbContext db, ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedGeographyAsync(cancellationToken);
        await SeedCategoriesAsync(cancellationToken);
        await SeedPlansAsync(cancellationToken);
        await SeedFeaturedOffersAsync(cancellationToken);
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
        var existingMunicipalities = await db.Municipalities.Select(m => m.Code).ToHashSetAsync(cancellationToken);
        if (existingMunicipalities.Count >= 1122)
        {
            return;
        }

        await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("divipola.json")
                                 ?? throw new InvalidOperationException("No se encontró el recurso divipola.json.");
        var rows = await JsonSerializer.DeserializeAsync<List<DivipolaRow>>(stream, cancellationToken: cancellationToken) ?? [];
        static double Parse(string value) => double.Parse(value.Replace(',', '.'), CultureInfo.InvariantCulture);

        var existingDepartments = await db.Departments.Select(d => d.Code).ToHashSetAsync(cancellationToken);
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
            db.Departments.Add(new Department
            {
                Code = group.Key,
                Name = name,
                Slug = TextUtils.Slugify(name),
                Location = GeoPoint.Create(lat, lng)
            });
        }

        foreach (var group in rows.Where(r => !existingMunicipalities.Contains(r.Code)).GroupBy(r => r.DepartmentCode))
        {
            var usedSlugs = new HashSet<string>(await db.Municipalities.Where(m => m.DepartmentCode == group.Key).Select(m => m.Slug).ToListAsync(cancellationToken));
            foreach (var row in group.OrderBy(r => r.Code))
            {
                var name = TextUtils.ToSpanishTitleCase(row.Name);
                var slug = TextUtils.Slugify(name);
                if (!usedSlugs.Add(slug))
                {
                    slug = $"{slug}-{row.Code}";
                    usedSlugs.Add(slug);
                }

                db.Municipalities.Add(new Municipality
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

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Geografía DIVIPOLA cargada: {Count} municipios.", rows.Count);
    }

    private static readonly (string Name, string Icon, string[] Children)[] Categories =
    [
        ("Restaurantes y comida", "utensils", ["Restaurantes", "Cafeterías y panaderías", "Comidas rápidas", "Bares y discotecas", "Heladerías y postres"]),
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
        ("Servicios generales", "wrench", ["Lavanderías", "Cerrajerías", "Mudanzas y transporte", "Limpieza y aseo"])
    ];

    private async Task SeedCategoriesAsync(CancellationToken cancellationToken)
    {
        var existing = await db.Categories.ToDictionaryAsync(c => c.Slug, cancellationToken);
        var order = 0;
        foreach (var (name, icon, children) in Categories)
        {
            order += 10;
            var slug = TextUtils.Slugify(name);
            if (!existing.TryGetValue(slug, out var parent))
            {
                parent = new Category { Name = name, Slug = slug, Icon = icon, SortOrder = order };
                db.Categories.Add(parent);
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
                db.Categories.Add(category);
                existing[childSlug] = category;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedPlansAsync(CancellationToken cancellationToken)
    {
        var plans = new[]
        {
            new SubscriptionPlan { Code = "gratis", Name = "Gratis", Description = "Ficha básica con fotos y servicios limitados.", MonthlyPriceCop = 0, MaxGalleryPhotos = 5, MaxServices = 5, IncludesAnalytics = false, SearchBoost = 0, IsDefault = true, SortOrder = 1 },
            new SubscriptionPlan { Code = "profesional", Name = "Profesional", Description = "Más fotos y servicios, estadísticas diarias e impulso en búsquedas.", MonthlyPriceCop = 49_900, MaxGalleryPhotos = 20, MaxServices = 30, IncludesAnalytics = true, SearchBoost = 1, SortOrder = 2 },
            new SubscriptionPlan { Code = "premium", Name = "Premium", Description = "Máxima visibilidad: galería amplia, estadísticas avanzadas e impulso doble.", MonthlyPriceCop = 99_900, MaxGalleryPhotos = 50, MaxServices = 100, IncludesAnalytics = true, SearchBoost = 2, SortOrder = 3 }
        };
        var codes = await db.SubscriptionPlans.Select(p => p.Code).ToHashSetAsync(cancellationToken);
        foreach (var plan in plans.Where(p => !codes.Contains(p.Code)))
        {
            db.SubscriptionPlans.Add(plan);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedFeaturedOffersAsync(CancellationToken cancellationToken)
    {
        if (await db.FeaturedOffers.AnyAsync(cancellationToken))
        {
            return;
        }

        db.FeaturedOffers.AddRange(
            new FeaturedOffer { Name = "Destacado municipal 7 días", Scope = FeaturedScope.Municipality, DurationDays = 7, PriceCop = 19_900 },
            new FeaturedOffer { Name = "Destacado municipal 30 días", Scope = FeaturedScope.Municipality, DurationDays = 30, PriceCop = 59_900 },
            new FeaturedOffer { Name = "Destacado departamental 30 días", Scope = FeaturedScope.Department, DurationDays = 30, PriceCop = 149_900 },
            new FeaturedOffer { Name = "Destacado nacional 30 días", Scope = FeaturedScope.National, DurationDays = 30, PriceCop = 399_900 });
        await db.SaveChangesAsync(cancellationToken);
    }
}
