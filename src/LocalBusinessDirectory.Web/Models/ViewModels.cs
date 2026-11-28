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

    /// <summary>Negocios alrededor (solo en el perfil de un lugar de interés).</summary>
    public IReadOnlyList<BusinessCardDto> NearbyBusinesses { get; init; } = [];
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
    public required ServicesDto Services { get; init; }
    public ServiceInput NewService { get; init; } = new();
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

    public static string Cop(long amount) => "$ " + amount.ToString("N0", Co);

    public static string Number(long value) => value.ToString("N0", Co);

    public static string Rating(decimal value) => value.ToString("0.0", Co);

    public static string Date(DateTime utc) => OpeningHours.ToColombiaTime(utc).ToString("d 'de' MMMM 'de' yyyy", Co);

    public static string DateTime(DateTime utc) => OpeningHours.ToColombiaTime(utc).ToString("dd/MM/yyyy HH:mm", Co);

    public static string Date(DateOnly date) => date.ToString("dddd d 'de' MMMM", Co);

    public static string Time(TimeOnly time) => time.ToString("h:mm tt", Co).Replace("a. m.", "a. m.").Replace("p. m.", "p. m.");

    public static string Distance(double meters) => meters < 1000 ? $"{meters:0} m" : $"{(meters / 1000).ToString("0.0", Co)} km";

    public static string Interval(TimeOnly opens, TimeOnly closes) => $"{Time(opens)} – {Time(closes)}";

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

/// <summary>Barra de búsqueda principal: país, ciudad y texto libre (Views/Shared/Search/_SearchBar).</summary>
/// <param name="Variant">"hero" (inicio) o "page" (cabecera de resultados).</param>
public sealed record SearchBarModel(string? Query, MunicipalityDto? City, string Variant = "hero", string Action = "/buscar", string? Kind = null);
