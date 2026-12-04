using LocalBusinessDirectory.Domain.Common;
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

/// <summary>Modelo del paginador.</summary>
/// <param name="Page">Número de página.</param>
/// <param name="TotalPages">Total de páginas.</param>
/// <param name="UrlFor">Construye la dirección de cada página.</param>
public sealed record PagerModel(int Page, int TotalPages, Func<int, string> UrlFor);

/// <summary>Elemento de la ruta de navegación.</summary>
/// <param name="Name">Nombre.</param>
/// <param name="Url">Dirección.</param>
public sealed record BreadcrumbItem(string Name, string? Url);

/// <summary>Modelo de la página de resultados.</summary>
public sealed class SearchPageViewModel
{
    /// <summary>Resultado.</summary>
    public required SearchResultDto Result { get; init; }

    /// <summary>Categorías.</summary>
    public required IReadOnlyList<CategoryDto> Categories { get; init; }

    /// <summary>Departamentos.</summary>
    public required IReadOnlyList<DepartmentDto> Departments { get; init; }

    /// <summary>Municipios.</summary>
    public required IReadOnlyList<MunicipalityDto> Municipalities { get; init; }

    /// <summary>Anuncio.</summary>
    public AdDto? Ad { get; init; }

    /// <summary>Título.</summary>
    public string Heading { get; init; } = "Buscar negocios";

    /// <summary>Introducción.</summary>
    public string? Intro { get; init; }

    /// <summary>Ruta de navegación.</summary>
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = [];

    /// <summary>Dirección a la que se envía el formulario.</summary>
    public string FormAction { get; init; } = "/buscar";

    /// <summary>Si se muestra el mapa.</summary>
    public bool MapView { get; init; }
}

/// <summary>Formulario de búsqueda avanzada (vista propia en /buscar/avanzada; los resultados se muestran en /buscar).</summary>
public sealed class AdvancedSearchViewModel
{
    /// <summary>Criterios de búsqueda.</summary>
    public required SearchCriteria Criteria { get; init; }

    /// <summary>Categorías.</summary>
    public required IReadOnlyList<CategoryDto> Categories { get; init; }

    /// <summary>Departamentos.</summary>
    public required IReadOnlyList<DepartmentDto> Departments { get; init; }

    /// <summary>Municipios.</summary>
    public required IReadOnlyList<MunicipalityDto> Municipalities { get; init; }

    /// <summary>Código DIVIPOLA del departamento.</summary>
    public string? DepartmentCode { get; init; }

    /// <summary>Filtros aplicados.</summary>
    public int ActiveFilters { get; init; }
}

/// <summary>Modelo de la ficha pública de un negocio.</summary>
public sealed class BusinessPageViewModel
{
    /// <summary>Detalle.</summary>
    public required BusinessDetailDto Detail { get; init; }

    /// <summary>Reseñas.</summary>
    public required ReviewPageDto Reviews { get; init; }

    /// <summary>Reseña del usuario actual.</summary>
    public ReviewDto? ViewerReview { get; init; }

    /// <summary>Si es favorito del usuario.</summary>
    public bool IsFavorite { get; init; }

    /// <summary>Si ya hay una reclamación pendiente.</summary>
    public bool HasPendingClaim { get; init; }

    /// <summary>Si hay sesión iniciada.</summary>
    public bool IsAuthenticated { get; init; }

    /// <summary>Si el correo está verificado.</summary>
    public bool EmailVerified { get; init; }

    /// <summary>Anuncio.</summary>
    public AdDto? Ad { get; init; }

    /// <summary>Formulario de reseña.</summary>
    public ReviewInput ReviewForm { get; init; } = new();

    /// <summary>Lugares de interés cercanos (perfil de lugar y de negocio).</summary>
    public IReadOnlyList<BusinessCardDto> NearbyPlaces { get; init; } = [];

    /// <summary>Negocios alrededor (perfil de negocio y de lugar de interés), del más cercano al más lejano.</summary>
    public IReadOnlyList<BusinessCardDto> NearbyBusinesses { get; init; } = [];

    /// <summary>Búsqueda en el mapa alrededor de la ficha, ordenada por distancia.</summary>
    /// <param name="kind">Tipo.</param>
    /// <returns>El texto resultante.</returns>
    public string NearbySearchUrl(string? kind = null) => string.Create(CultureInfo.InvariantCulture,
        $"/buscar?lat={Detail.Data.Latitude:0.######}&lng={Detail.Data.Longitude:0.######}&radio=1&orden=Distance&vista=mapa{(kind is null ? "" : "&tipo=" + kind)}");
}

/// <summary>Modelo del formulario de negocio.</summary>
public sealed class BusinessFormViewModel
{
    /// <summary>Identificador.</summary>
    public Guid? Id { get; init; }

    /// <summary>Slug de la dirección pública.</summary>
    public string? Slug { get; init; }

    /// <summary>Estado.</summary>
    public BusinessStatus? Status { get; init; }

    /// <summary>Motivo del estado.</summary>
    public string? StatusReason { get; init; }

    /// <summary>Datos del formulario.</summary>
    public required BusinessInput Input { get; init; }

    /// <summary>Categorías.</summary>
    public required IReadOnlyList<CategoryDto> Categories { get; init; }

    /// <summary>Departamentos.</summary>
    public required IReadOnlyList<DepartmentDto> Departments { get; init; }

    /// <summary>Municipios.</summary>
    public required IReadOnlyList<MunicipalityDto> Municipalities { get; init; }

    /// <summary>Solo administradores, al crear: pueden registrar un lugar de interés en vez de un negocio.</summary>
    public bool CanChooseKind { get; init; }

    /// <summary>Si es un lugar de interés.</summary>
    public bool IsPlace => Input.Kind == ListingKind.Place;
}

/// <summary>Modelo de la página de horarios.</summary>
public sealed class ScheduleViewModel
{
    /// <summary>Horario.</summary>
    public required ScheduleDto Schedule { get; init; }

    /// <summary>Datos de la nueva excepción.</summary>
    public HourExceptionInput NewException { get; init; } = new();
}

/// <summary>Modelo de la página de productos y servicios.</summary>
public sealed class ServicesViewModel
{
    /// <summary>Valor de <c>?categoria=</c> para ver los productos sin categoría.</summary>
    public const string UncategorizedKey = "sin";

    /// <summary>Productos y servicios.</summary>
    public required ServicesDto Services { get; init; }

    /// <summary>Datos del nuevo producto o servicio.</summary>
    public ServiceInput NewService { get; init; } = new();

    /// <summary>Categoría que se está viendo: null = todas, <see cref="Guid.Empty"/> = sin categoría.</summary>
    public Guid? Filter { get; init; }

    /// <summary>Clave del filtro.</summary>
    public string? FilterKey => Filter is null ? null : Filter == Guid.Empty ? UncategorizedKey : Filter.ToString();

    /// <summary>Si se muestra.</summary>
    public IReadOnlyList<ServiceDto> Visible => Filter switch
    {
        null => Services.Services,
        { } f when f == Guid.Empty => Services.Services.Where(s => s.CategoryId is null || Services.Categories.All(c => c.Id != s.CategoryId)).ToList(),
        { } f => Services.Services.Where(s => s.CategoryId == f).ToList()
    };

    /// <summary>Interpreta el filtro de categoría.</summary>
    /// <param name="value">Valor.</param>
    /// <param name="categories">Categorías.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    public static Guid? ParseFilter(string? value, IReadOnlyList<OfferingCategoryDto> categories) =>
        value == UncategorizedKey ? Guid.Empty
        : Guid.TryParse(value, out var id) && categories.Any(c => c.Id == id) ? id
        : null;
}

/// <summary>Modelo de la página de seguridad.</summary>
public sealed class SecurityViewModel
{
    /// <summary>Perfil.</summary>
    public required ProfileDto Profile { get; init; }

    /// <summary>Sesiones.</summary>
    public required IReadOnlyList<ActiveSessionDto> Sessions { get; init; }

    /// <summary>Proveedores que se pueden vincular.</summary>
    public required IReadOnlyList<string> AvailableProviders { get; init; }

    /// <summary>Datos para cambiar la contraseña.</summary>
    public ChangePasswordInput ChangePassword { get; init; } = new();
}

/// <summary>Modelo del formulario de reporte.</summary>
public sealed class ReportFormViewModel
{
    /// <summary>Nombre de lo reportado.</summary>
    public required string TargetName { get; init; }

    /// <summary>Dirección para volver.</summary>
    public required string BackUrl { get; init; }

    /// <summary>Dirección del artículo.</summary>
    public required string PostUrl { get; init; }

    /// <summary>Motivos.</summary>
    public required IReadOnlyList<ReportReason> Reasons { get; init; }

    /// <summary>Datos del formulario.</summary>
    public LocalBusinessDirectory.Application.Moderation.ReportInput Input { get; init; } = new();
}

/// <summary>Modelo del formulario de reclamación de un negocio.</summary>
public sealed class ClaimFormViewModel
{
    /// <summary>Nombre del negocio.</summary>
    public required string BusinessName { get; init; }

    /// <summary>Slug del negocio.</summary>
    public required string BusinessSlug { get; init; }

    /// <summary>Datos del formulario.</summary>
    public LocalBusinessDirectory.Application.Moderation.ClaimInput Input { get; init; } = new();
}

/// <summary>Formato de valores para mostrar en las vistas.</summary>
public static class Format
{
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    // Espacio no separable: en tarjetas estrechas el "$" no debe quedar solo al final de una línea.
    /// <summary>Valor en pesos colombianos.</summary>
    /// <param name="amount">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string Cop(long amount) => "$ " + amount.ToString("N0", Co);

    /// <summary>Número con separadores.</summary>
    /// <param name="value">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string Number(long value) => value.ToString("N0", Co);

    /// <summary>Calificación con un decimal.</summary>
    /// <param name="value">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string Rating(decimal value) => value.ToString("0.0", Co);

    /// <summary>Fecha en español.</summary>
    /// <param name="utc">Fecha en UTC.</param>
    /// <returns>El texto resultante.</returns>
    public static string Date(DateTime utc) => ColombiaTime.FromUtc(utc).ToString("d 'de' MMMM 'de' yyyy", Co);

    /// <summary>Fecha y hora en español.</summary>
    /// <param name="utc">Fecha en UTC.</param>
    /// <returns>El texto resultante.</returns>
    public static string DateTime(DateTime utc) => ColombiaTime.FromUtc(utc).ToString("dd/MM/yyyy HH:mm", Co);

    /// <summary>Fecha de calendario en español, con año y sin día de la semana.</summary>
    /// <param name="date">Fecha.</param>
    /// <returns>El texto resultante.</returns>
    public static string LongDate(DateOnly date) => date.ToString("d 'de' MMMM 'de' yyyy", Co);

    /// <summary>Fecha en español.</summary>
    /// <param name="date">Fecha.</param>
    /// <returns>El texto resultante.</returns>
    public static string Date(DateOnly date) => date.ToString("dddd d 'de' MMMM", Co);

    /// <summary>Hora en formato de 12 horas.</summary>
    /// <param name="time">Hora.</param>
    /// <returns>El texto resultante.</returns>
    public static string Time(TimeOnly time) => time.ToString("h:mm tt", Co).Replace("a. m.", "a. m.").Replace("p. m.", "p. m.");

    /// <summary>Distancia en metros o kilómetros.</summary>
    /// <param name="meters">Metros.</param>
    /// <returns>El texto resultante.</returns>
    public static string Distance(double meters) => meters < 1000 ? $"{meters:0} m" : $"{(meters / 1000).ToString("0.0", Co)} km";

    /// <summary>Intervalo de horas.</summary>
    /// <param name="opens">Hora de apertura.</param>
    /// <param name="closes">Hora de cierre.</param>
    /// <returns>El texto resultante.</returns>
    public static string Interval(TimeOnly opens, TimeOnly closes) => $"{Time(opens)} – {Time(closes)}";

    /// <summary>«cierra a las 11:00 p. m.», «abre mañana a las 7:00 a. m.», «abre el lunes a las…».</summary>
    /// <param name="change">Próximo cambio de estado.</param>
    /// <param name="today">Fecha actual en Colombia.</param>
    /// <returns>El texto resultante.</returns>
    public static string NextChange(OpenChange change, DateOnly today)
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
            _ => $"abre el {OpeningHours.DayName(today.AddDays(change.DaysAhead).DayOfWeek).ToLowerInvariant()} {at}"
        };
    }

    /// <summary>Nombre público abreviado del autor de una reseña: «Laura Martínez» → «Laura M.».</summary>
    /// <param name="displayName">Nombre para mostrar.</param>
    /// <returns>El texto resultante.</returns>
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

    /// <summary>Precio desde.</summary>
    /// <param name="amount">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string PriceFrom(long amount) => "Desde " + Cop(amount);

    /// <summary>Recorta un texto a una frase corta para citarla, sin partir palabras.</summary>
    /// <param name="text">Texto.</param>
    /// <param name="max">Máximo.</param>
    /// <returns>El texto resultante.</returns>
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

    /// <summary>Nombre del estado.</summary>
    /// <param name="status">Estado.</param>
    /// <returns>El texto resultante.</returns>
    public static string Status(BusinessStatus status) => status switch
    {
        BusinessStatus.Published => "Publicado",
        BusinessStatus.UnderReview => "En revisión",
        BusinessStatus.Unpublished => "Despublicado",
        _ => "Suspendido"
    };

    /// <summary>Clase de la insignia del estado.</summary>
    /// <param name="status">Estado.</param>
    /// <returns>El texto resultante.</returns>
    public static string StatusBadge(BusinessStatus status) => status switch
    {
        BusinessStatus.Published => "badge-green",
        BusinessStatus.UnderReview => "badge-amber",
        BusinessStatus.Unpublished => "badge-slate",
        _ => "badge-red"
    };

    /// <summary>Nombre del motivo del reporte.</summary>
    /// <param name="reason">Motivo.</param>
    /// <returns>El texto resultante.</returns>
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

    /// <summary>Nombre del estado de vigencia.</summary>
    /// <param name="status">Estado.</param>
    /// <returns>El texto resultante.</returns>
    public static string Entitlement(EntitlementStatus status) => status switch
    {
        EntitlementStatus.PendingPayment => "Pendiente de pago",
        EntitlementStatus.Active => "Activo",
        EntitlementStatus.Expired => "Vencido",
        _ => "Cancelado"
    };

    /// <summary>Nombre del estado de la orden.</summary>
    /// <param name="status">Estado.</param>
    /// <returns>El texto resultante.</returns>
    public static string Order(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Pendiente",
        OrderStatus.Paid => "Pagada",
        _ => "Anulada"
    };

    /// <summary>Nombre del concepto de la orden.</summary>
    /// <param name="kind">Tipo.</param>
    /// <returns>El texto resultante.</returns>
    public static string OrderKindName(OrderKind kind) => kind switch
    {
        OrderKind.Subscription => "Suscripción",
        OrderKind.Featured => "Destacado",
        _ => "Publicidad"
    };

    /// <summary>Nombre del ámbito.</summary>
    /// <param name="scope">Ámbito.</param>
    /// <returns>El texto resultante.</returns>
    public static string Scope(FeaturedScope scope) => scope switch
    {
        FeaturedScope.National => "Nacional",
        FeaturedScope.Department => "Departamental",
        _ => "Municipal"
    };

    /// <summary>Nombre del espacio publicitario.</summary>
    /// <param name="slot">Espacio publicitario.</param>
    /// <returns>El texto resultante.</returns>
    public static string Slot(AdSlot slot) => slot switch
    {
        AdSlot.HomeBanner => "Banner de inicio",
        AdSlot.SearchResults => "Resultados de búsqueda",
        _ => "Ficha de negocio"
    };

    /// <summary>Nombre del tipo de evento.</summary>
    /// <param name="type">Tipo.</param>
    /// <returns>El texto resultante.</returns>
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

    /// <summary>Nombre del medio de pago.</summary>
    /// <param name="method">Medio de pago.</param>
    /// <returns>El texto resultante.</returns>
    public static string Payment(PaymentMethod? method) => method switch
    {
        PaymentMethod.BankTransfer => "Transferencia/consignación",
        PaymentMethod.Cash => "Efectivo",
        PaymentMethod.Other => "Otro",
        _ => "—"
    };

    /// <summary>Cantidad con su palabra en singular o plural.</summary>
    /// <param name="count">Cantidad.</param>
    /// <param name="singular">Palabra en singular.</param>
    /// <param name="plural">Palabra en plural.</param>
    /// <returns>El texto resultante.</returns>
    public static string Plural(int count, string singular, string plural) => $"{Number(count)} {(count == 1 ? singular : plural)}";
}

/// <summary>Datos de una gráfica de estadísticas.</summary>
/// <param name="Title">Título.</param>
/// <param name="Data">Datos base.</param>
public sealed record StatsChartModel(string Title, IReadOnlyList<DailyCount> Data);

/// <summary>Estado vacío reutilizable: icono, título, explicación y una acción opcional (docs/design/04-sistema-diseno.md §15).</summary>
/// <param name="Icon">Icono.</param>
/// <param name="Title">Título.</param>
/// <param name="Message">Mensaje.</param>
/// <param name="ActionText">Texto del botón.</param>
/// <param name="ActionUrl">Dirección del botón.</param>
public sealed record EmptyStateModel(string Icon, string Title, string Message, string? ActionText = null, string? ActionUrl = null);

/// <summary>Una reseña en la lista o en las opiniones destacadas (<c>Reviews/_ReviewItem</c>).</summary>
/// <param name="Review">Reseña.</param>
/// <param name="ReportUrl">Dirección para reportar.</param>
/// <param name="Compact">Si se muestra en versión compacta.</param>
public sealed record ReviewItemModel(ReviewDto Review, string? ReportUrl, bool Compact = false);

/// <summary>Barra de búsqueda principal: país, ciudad y texto libre (Views/Shared/Search/_SearchBar).</summary>
/// <param name="Variant">"hero" (inicio) o "page" (cabecera de resultados).</param>
/// <param name="Query">Texto buscado.</param>
/// <param name="City">Ciudad.</param>
/// <param name="Action">Acción.</param>
/// <param name="Kind">Tipo.</param>
public sealed record SearchBarModel(string? Query, MunicipalityDto? City, string Variant = "hero", string Action = "/buscar", string? Kind = null);

/// <summary>
/// Cargador de imágenes (Shared/Forms/_ImageDropzone): zona para arrastrar o elegir, vista previa y validación.
/// <paramref name="Shape"/>: "square" (logo), "wide" (portada) o "gallery" (varias fotos, con lista de progreso).
/// </summary>
/// <param name="Id">Identificador.</param>
/// <param name="Title">Título.</param>
/// <param name="Hint">Ayuda del campo.</param>
/// <param name="Shape">Forma del icono o recorte.</param>
/// <param name="CurrentUrl">Dirección actual.</param>
/// <param name="Multiple">Si admite varios archivos.</param>
/// <param name="MaxFiles">Máximo de archivos.</param>
/// <param name="Name">Nombre.</param>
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
    /// <summary>Tipos de archivo admitidos.</summary>
    public const string Accept = "image/jpeg,image/png,image/webp";

    /// <summary>Tamaño máximo en bytes.</summary>
    public static long MaxBytes => LocalBusinessDirectory.Application.Businesses.ImageSignature.MaxBytes;
}

/// <summary>Serie de una gráfica de tendencia (UI/_TrendChart).</summary>
/// <param name="Name">Nombre.</param>
/// <param name="Color">Color.</param>
/// <param name="Data">Datos base.</param>
/// <param name="Filled">Si el icono va relleno.</param>
public sealed record TrendSeries(string Name, string Color, IReadOnlyList<DailyCount> Data, bool Filled = false);

/// <summary>Gráfica de líneas por día con ejes y cuadrícula (UI/_TrendChart).</summary>
/// <param name="Title">Título.</param>
/// <param name="Series">Serie de datos.</param>
/// <param name="Subtitle">Subtítulo.</param>
public sealed record TrendChartModel(string Title, IReadOnlyList<TrendSeries> Series, string? Subtitle = null);

/// <summary>Botón flotante de favoritos con su lengüeta de accesos rápidos (UI/_FavoritesFab).</summary>
/// <param name="FirstName">Nombre de pila.</param>
/// <param name="CityName">Nombre del municipio elegido.</param>
/// <param name="CityCode">Código del municipio elegido.</param>
public sealed record FavoritesFabModel(string? FirstName, string? CityName, string? CityCode);

/// <summary>Galería pública de una ficha con la plantilla que permite su plan (Listings/_Gallery).</summary>
/// <param name="Photos">Fotos.</param>
/// <param name="Layout">Plantilla de galería.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
public sealed record GalleryViewModel(IReadOnlyList<GalleryPhoto> Photos, GalleryLayout Layout, string BusinessName);
