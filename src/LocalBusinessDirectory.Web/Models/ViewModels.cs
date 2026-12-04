using System.Globalization;
using LocalBusinessDirectory.Application.Analytics;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Domain.Operations;

namespace LocalBusinessDirectory.Web.Models;

public sealed record PagerModel(int Page, int TotalPages, Func<int, string> UrlFor);

public sealed record BreadcrumbItem(string Name, string? Url);

public sealed class SearchPageViewModel
{
    public required SearchResultDto Result { get; init; }
    public required IReadOnlyList<CategoryDto> Categories { get; init; }
    public required IReadOnlyList<DepartmentDto> Departments { get; init; }
    public required IReadOnlyList<MunicipalityDto> Municipalities { get; init; }
    public AdDto? Ad { get; init; }
    public string Heading { get; init; } = "Buscar negocios";
    public string? Intro { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = [];
    public string FormAction { get; init; } = "/buscar";
    public bool MapView { get; init; }
}

/// <summary>Formulario de búsqueda avanzada (vista propia en /buscar/avanzada; los resultados se muestran en /buscar).</summary>
public sealed class AdvancedSearchViewModel
{
    public required SearchCriteria Criteria { get; init; }
    public required IReadOnlyList<CategoryDto> Categories { get; init; }
    public required IReadOnlyList<DepartmentDto> Departments { get; init; }
    public required IReadOnlyList<MunicipalityDto> Municipalities { get; init; }
    public string? DepartmentCode { get; init; }
    public int ActiveFilters { get; init; }
}

public sealed class BusinessPageViewModel
{
    public required BusinessDetailDto Detail { get; init; }
    public required ReviewPageDto Reviews { get; init; }
    public ReviewDto? ViewerReview { get; init; }
    public bool IsFavorite { get; init; }
    public bool HasPendingClaim { get; init; }
    public bool IsAuthenticated { get; init; }
    public bool EmailVerified { get; init; }
    public AdDto? Ad { get; init; }
    public ReviewInput ReviewForm { get; init; } = new();

    /// <summary>Lugares de interés cercanos (perfil de lugar y de negocio).</summary>
    public IReadOnlyList<BusinessCardDto> NearbyPlaces { get; init; } = [];

    /// <summary>Negocios alrededor (perfil de negocio y de lugar de interés), del más cercano al más lejano.</summary>
    public IReadOnlyList<BusinessCardDto> NearbyBusinesses { get; init; } = [];

    /// <summary>Búsqueda en el mapa alrededor de la ficha, ordenada por distancia.</summary>
    public string NearbySearchUrl(string? kind = null) => string.Create(CultureInfo.InvariantCulture,
        $"/buscar?lat={Detail.Data.Latitude:0.######}&lng={Detail.Data.Longitude:0.######}&radio=1&orden=Distance&vista=mapa{(kind is null ? "" : "&tipo=" + kind)}");
}

public sealed class BusinessFormViewModel
{
    public Guid? Id { get; init; }
    public string? Slug { get; init; }
    public BusinessStatus? Status { get; init; }
    public string? StatusReason { get; init; }
    public required BusinessInput Input { get; init; }
    public required IReadOnlyList<CategoryDto> Categories { get; init; }
    public required IReadOnlyList<DepartmentDto> Departments { get; init; }
    public required IReadOnlyList<MunicipalityDto> Municipalities { get; init; }

    /// <summary>Solo administradores, al crear: pueden registrar un lugar de interés en vez de un negocio.</summary>
    public bool CanChooseKind { get; init; }

    public bool IsPlace => Input.Kind == ListingKind.Place;
}

public sealed class ScheduleViewModel
{
    public required ScheduleDto Schedule { get; init; }
    public HourExceptionInput NewException { get; init; } = new();
}

public sealed class ServicesViewModel
{
    /// <summary>Valor de <c>?categoria=</c> para ver los productos sin categoría.</summary>
    public const string UncategorizedKey = "sin";

    public required ServicesDto Services { get; init; }
    public ServiceInput NewService { get; init; } = new();

    /// <summary>Categoría que se está viendo: null = todas, <see cref="Guid.Empty"/> = sin categoría.</summary>
    public Guid? Filter { get; init; }

    public string? FilterKey => Filter is null ? null : Filter == Guid.Empty ? UncategorizedKey : Filter.ToString();

    public IReadOnlyList<ServiceDto> Visible => Filter switch
    {
        null => Services.Services,
        { } f when f == Guid.Empty => Services.Services.Where(s => s.CategoryId is null || Services.Categories.All(c => c.Id != s.CategoryId)).ToList(),
        { } f => Services.Services.Where(s => s.CategoryId == f).ToList()
    };

    public static Guid? ParseFilter(string? value, IReadOnlyList<OfferingCategoryDto> categories) =>
        value == UncategorizedKey ? Guid.Empty
        : Guid.TryParse(value, out var id) && categories.Any(c => c.Id == id) ? id
        : null;
}

public sealed class SecurityViewModel
{
    public required ProfileDto Profile { get; init; }
    public required IReadOnlyList<ActiveSessionDto> Sessions { get; init; }
    public required IReadOnlyList<string> AvailableProviders { get; init; }
    public ChangePasswordInput ChangePassword { get; init; } = new();
}

public sealed class ReportFormViewModel
{
    public required string TargetName { get; init; }
    public required string BackUrl { get; init; }
    public required string PostUrl { get; init; }
    public required IReadOnlyList<ReportReason> Reasons { get; init; }
    public LocalBusinessDirectory.Application.Moderation.ReportInput Input { get; init; } = new();
}

public sealed class ClaimFormViewModel
{
    public required string BusinessName { get; init; }
    public required string BusinessSlug { get; init; }
    public LocalBusinessDirectory.Application.Moderation.ClaimInput Input { get; init; } = new();
}

public static class Format
{
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    // Espacio no separable: en tarjetas estrechas el "$" no debe quedar solo al final de una línea.
    public static string Cop(long amount) => "$ " + amount.ToString("N0", Co);

    public static string Number(long value) => value.ToString("N0", Co);

    public static string Rating(decimal value) => value.ToString("0.0", Co);

    public static string Date(DateTime utc) => OpeningHours.ToColombiaTime(utc).ToString("d 'de' MMMM 'de' yyyy", Co);

    public static string DateTime(DateTime utc) => OpeningHours.ToColombiaTime(utc).ToString("dd/MM/yyyy HH:mm", Co);

    public static string Date(DateOnly date) => date.ToString("dddd d 'de' MMMM", Co);

    public static string Time(TimeOnly time) => time.ToString("h:mm tt", Co).Replace("a. m.", "a. m.").Replace("p. m.", "p. m.");

    public static string Distance(double meters) => meters < 1000 ? $"{meters:0} m" : $"{(meters / 1000).ToString("0.0", Co)} km";

    public static string Interval(TimeOnly opens, TimeOnly closes) => $"{Time(opens)} – {Time(closes)}";

    /// <summary>«cierra a las 11:00 p. m.», «abre mañana a las 7:00 a. m.», «abre el lunes a las…».</summary>
    public static string NextChange(OpenChange change)
    {
        var at = (change.Time.Hour is 1 or 13 ? "a la " : "a las ") + Time(change.Time);
        if (change.Closes)
        {
            return change.DaysAhead <= 0 || change.Time.Hour < 6 ? $"cierra {at}" : $"cierra mañana {at}";
        }

        return change.DaysAhead switch
        {
            <= 0 => $"abre hoy {at}",
            1 => $"abre mañana {at}",
            _ => $"abre el {OpeningHours.DayName(DateOnly.FromDateTime(OpeningHours.ToColombiaTime(System.DateTime.UtcNow)).AddDays(change.DaysAhead).DayOfWeek).ToLowerInvariant()} {at}"
        };
    }

    /// <summary>Nombre público abreviado del autor de una reseña: «Laura Martínez» → «Laura M.».</summary>
    public static string ShortName(string displayName)
    {
        var parts = displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "Usuario de Nayuba",
            1 => parts[0],
            _ => $"{parts[0]} {char.ToUpper(parts[^1][0], Co)}."
        };
    }

    public static string PriceFrom(long amount) => "Desde " + Cop(amount);

    /// <summary>Recorta un texto a una frase corta para citarla, sin partir palabras.</summary>
    public static string Excerpt(string text, int max = 140)
    {
        var clean = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (clean.Length <= max)
        {
            return clean;
        }

        var cut = clean.LastIndexOf(' ', max);
        return clean[..(cut > max / 2 ? cut : max)].TrimEnd(',', '.', ';', ':') + "…";
    }

    public static string Status(BusinessStatus status) => status switch
    {
        BusinessStatus.Published => "Publicado",
        BusinessStatus.UnderReview => "En revisión",
        BusinessStatus.Unpublished => "Despublicado",
        _ => "Suspendido"
    };

    public static string StatusBadge(BusinessStatus status) => status switch
    {
        BusinessStatus.Published => "badge-green",
        BusinessStatus.UnderReview => "badge-amber",
        BusinessStatus.Unpublished => "badge-slate",
        _ => "badge-red"
    };

    public static string Reason(ReportReason reason) => reason switch
    {
        ReportReason.FalseInformation => "Información falsa o incorrecta",
        ReportReason.Duplicate => "Negocio duplicado",
        ReportReason.PermanentlyClosed => "Cerrado permanentemente",
        ReportReason.Inappropriate => "Contenido inapropiado",
        ReportReason.Fraud => "Fraude o suplantación",
        ReportReason.Offensive => "Lenguaje ofensivo",
        ReportReason.Spam => "Spam o publicidad",
        ReportReason.ConflictOfInterest => "Conflicto de interés",
        ReportReason.FakeReview => "Reseña falsa",
        _ => "Otro motivo"
    };

    public static string Entitlement(EntitlementStatus status) => status switch
    {
        EntitlementStatus.PendingPayment => "Pendiente de pago",
        EntitlementStatus.Active => "Activo",
        EntitlementStatus.Expired => "Vencido",
        _ => "Cancelado"
    };

    public static string Order(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Pendiente",
        OrderStatus.Paid => "Pagada",
        _ => "Anulada"
    };

    public static string OrderKindName(OrderKind kind) => kind switch
    {
        OrderKind.Subscription => "Suscripción",
        OrderKind.Featured => "Destacado",
        _ => "Publicidad"
    };

    public static string Scope(FeaturedScope scope) => scope switch
    {
        FeaturedScope.National => "Nacional",
        FeaturedScope.Department => "Departamental",
        _ => "Municipal"
    };

    public static string Slot(AdSlot slot) => slot switch
    {
        AdSlot.HomeBanner => "Banner de inicio",
        AdSlot.SearchResults => "Resultados de búsqueda",
        _ => "Ficha de negocio"
    };

    public static string EventName(BusinessEventType type) => type switch
    {
        BusinessEventType.View => "Visitas a la ficha",
        BusinessEventType.SearchImpression => "Apariciones en búsquedas",
        BusinessEventType.PhoneClick => "Clics en teléfono",
        BusinessEventType.WhatsAppClick => "Clics en WhatsApp",
        BusinessEventType.WebsiteClick => "Clics en sitio web",
        BusinessEventType.EmailClick => "Clics en correo",
        _ => "Clics en cómo llegar"
    };

    public static string Payment(PaymentMethod? method) => method switch
    {
        PaymentMethod.BankTransfer => "Transferencia/consignación",
        PaymentMethod.Cash => "Efectivo",
        PaymentMethod.Other => "Otro",
        _ => "—"
    };

    public static string Plural(int count, string singular, string plural) => $"{Number(count)} {(count == 1 ? singular : plural)}";
}

public sealed record StatsChartModel(string Title, IReadOnlyList<DailyCount> Data);

/// <summary>Estado vacío reutilizable: icono, título, explicación y una acción opcional (docs/design/04-sistema-diseno.md §15).</summary>
public sealed record EmptyStateModel(string Icon, string Title, string Message, string? ActionText = null, string? ActionUrl = null);

/// <summary>Una reseña en la lista o en las opiniones destacadas (<c>Reviews/_ReviewItem</c>).</summary>
public sealed record ReviewItemModel(ReviewDto Review, string? ReportUrl, bool Compact = false);

/// <summary>Barra de búsqueda principal: país, ciudad y texto libre (Views/Shared/Search/_SearchBar).</summary>
/// <param name="Variant">"hero" (inicio) o "page" (cabecera de resultados).</param>
public sealed record SearchBarModel(string? Query, MunicipalityDto? City, string Variant = "hero", string Action = "/buscar", string? Kind = null);

/// <summary>
/// Cargador de imágenes (Shared/Forms/_ImageDropzone): zona para arrastrar o elegir, vista previa y validación.
/// <paramref name="Shape"/>: "square" (logo), "wide" (portada) o "gallery" (varias fotos, con lista de progreso).
/// </summary>
public sealed record ImageDropzoneModel(
    string Id,
    string Title,
    string Hint,
    string Shape = "gallery",
    string? CurrentUrl = null,
    bool Multiple = false,
    int MaxFiles = 1,
    string Name = "file")
{
    public const string Accept = "image/jpeg,image/png,image/webp";
    public static long MaxBytes => LocalBusinessDirectory.Application.Businesses.ImageSignature.MaxBytes;
}

/// <summary>Serie de una gráfica de tendencia (UI/_TrendChart).</summary>
public sealed record TrendSeries(string Name, string Color, IReadOnlyList<DailyCount> Data, bool Filled = false);

/// <summary>Gráfica de líneas por día con ejes y cuadrícula (UI/_TrendChart).</summary>
public sealed record TrendChartModel(string Title, IReadOnlyList<TrendSeries> Series, string? Subtitle = null);

/// <summary>Botón flotante de favoritos con su lengüeta de accesos rápidos (UI/_FavoritesFab).</summary>
public sealed record FavoritesFabModel(string? FirstName, string? CityName, string? CityCode);

/// <summary>Galería pública de una ficha con la plantilla que permite su plan (Listings/_Gallery).</summary>
public sealed record GalleryViewModel(IReadOnlyList<GalleryPhoto> Photos, GalleryLayout Layout, string BusinessName);
