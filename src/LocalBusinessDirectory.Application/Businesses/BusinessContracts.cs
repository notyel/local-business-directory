using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Businesses;
using NetTopologySuite.Geometries;

namespace LocalBusinessDirectory.Application.Businesses;

public sealed class BusinessInput
{
    /// <summary>Comercio o lugar de interés. Solo los administradores registran lugares; no cambia después de crear la ficha.</summary>
    [Display(Name = "Tipo de ficha")]
    public ListingKind Kind { get; set; } = ListingKind.Business;

    /// <summary>Datos editoriales cuando la ficha es un lugar de interés.</summary>
    public PlaceInput Place { get; set; } = new();

    [Required(ErrorMessage = "Ingresa el nombre.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 120 caracteres.")]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa una descripción corta.")]
    [StringLength(200, MinimumLength = 20, ErrorMessage = "La descripción corta debe tener entre 20 y 200 caracteres.")]
    [Display(Name = "Descripción corta")]
    public string ShortDescription { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "La descripción no puede superar 4.000 caracteres.")]
    [Display(Name = "Descripción detallada")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Selecciona la categoría principal.")]
    [Display(Name = "Categoría principal")]
    public int? PrimaryCategoryId { get; set; }

    [Display(Name = "Categorías secundarias")]
    public List<int> SecondaryCategoryIds { get; set; } = [];

    [Required(ErrorMessage = "Selecciona el departamento.")]
    [Display(Name = "Departamento")]
    public string? DepartmentCode { get; set; }

    [Required(ErrorMessage = "Selecciona el municipio.")]
    [Display(Name = "Municipio")]
    public string? MunicipalityCode { get; set; }

    [Required(ErrorMessage = "Ingresa la dirección.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "La dirección debe tener entre 5 y 200 caracteres.")]
    [Display(Name = "Dirección")]
    public string Address { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Barrio")]
    public string? Neighborhood { get; set; }

    [Required(ErrorMessage = "Indica la ubicación en el mapa o escribe las coordenadas.")]
    [Range(-90, 90, ErrorMessage = "Latitud inválida.")]
    [Display(Name = "Latitud")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Indica la ubicación en el mapa o escribe las coordenadas.")]
    [Range(-180, 180, ErrorMessage = "Longitud inválida.")]
    [Display(Name = "Longitud")]
    public double? Longitude { get; set; }

    [StringLength(20)]
    [Display(Name = "Teléfono")]
    public string? Phone { get; set; }

    [StringLength(20)]
    [Display(Name = "WhatsApp")]
    public string? WhatsApp { get; set; }

    [EmailAddress(ErrorMessage = "Correo inválido.")]
    [StringLength(254)]
    [Display(Name = "Correo de contacto")]
    public string? Email { get; set; }

    [StringLength(300)]
    [Display(Name = "Sitio web")]
    public string? Website { get; set; }

    [StringLength(300)]
    [Display(Name = "Facebook")]
    public string? FacebookUrl { get; set; }

    [StringLength(300)]
    [Display(Name = "Instagram")]
    public string? InstagramUrl { get; set; }

    [StringLength(300)]
    [Display(Name = "TikTok")]
    public string? TikTokUrl { get; set; }

    [StringLength(300)]
    [Display(Name = "X (Twitter)")]
    public string? XUrl { get; set; }

    [StringLength(300)]
    [Display(Name = "YouTube")]
    public string? YouTubeUrl { get; set; }
}

public sealed record BusinessRegistrationResult(Guid Id, string Slug, BusinessStatus Status);

public sealed record OwnedBusinessRow(Guid Id, string Name, string Slug, BusinessStatus Status, string? StatusReason, string MunicipalityName, string CategoryName, decimal RatingAverage, int ReviewCount, bool IsVerified, string? LogoKey, DateTime CreatedAt);

public sealed record BusinessEditDto(Guid Id, string Slug, BusinessStatus Status, string? StatusReason, BusinessInput Input)
{
    public bool IsPlace => Input.Kind == ListingKind.Place;
}

public sealed class HourIntervalInput
{
    public DayOfWeek Day { get; set; }
    public TimeOnly? OpensAt { get; set; }
    public TimeOnly? ClosesAt { get; set; }
}

public sealed class HourExceptionInput
{
    [Required(ErrorMessage = "Selecciona la fecha.")]
    [Display(Name = "Fecha")]
    public DateOnly? Date { get; set; }

    [Display(Name = "Cerrado todo el día")]
    public bool IsClosed { get; set; } = true;

    [Display(Name = "Abre")]
    public TimeOnly? OpensAt { get; set; }

    [Display(Name = "Cierra")]
    public TimeOnly? ClosesAt { get; set; }

    [StringLength(120)]
    [Display(Name = "Nota")]
    public string? Note { get; set; }
}

public sealed record HourExceptionDto(Guid Id, DateOnly Date, bool IsClosed, TimeOnly? OpensAt, TimeOnly? ClosesAt, string? Note);

public sealed record ScheduleDto(Guid BusinessId, string BusinessName, string Slug, IReadOnlyList<HourInterval> Weekly, IReadOnlyList<HourExceptionDto> Exceptions);

public sealed class ServiceInput
{
    [Required(ErrorMessage = "Ingresa el nombre del servicio o producto.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Precio inválido.")]
    [Display(Name = "Precio desde (COP)")]
    public long? PriceFrom { get; set; }

    [Range(0, 1000)]
    [Display(Name = "Orden")]
    public int SortOrder { get; set; }
}

public sealed record ServiceDto(Guid Id, string Name, string? Description, long? PriceFrom, int SortOrder);

public sealed record ServicesDto(Guid BusinessId, string BusinessName, string Slug, IReadOnlyList<ServiceDto> Services, int MaxServices, string PlanName);

public interface IBusinessRepository : IRepository<Business>
{
    Task<Business?> FindAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Business?> FindWithScheduleAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Business?> FindWithServicesAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Business?> FindWithImagesAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Business?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<bool> SlugInUseAsync(string slug, Guid? excludeId, CancellationToken cancellationToken = default);
    void AddSlugHistory(BusinessSlugHistory history);
    Task RemoveSlugHistoryAsync(string slug, Guid businessId, CancellationToken cancellationToken = default);
    Task<string?> FindCurrentSlugByHistoryAsync(string oldSlug, CancellationToken cancellationToken = default);
    Task<bool> HasPossibleDuplicateAsync(string normalizedName, Point location, double meters, IReadOnlyCollection<string> phones, Guid? excludeId, CancellationToken cancellationToken = default);
    Task<int> CountCreatedByOwnerSinceAsync(Guid ownerId, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OwnedBusinessRow>> ListOwnedAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetServiceNamesAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task RecalculateRatingAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task<int> RecalculateFavoritesAsync(Guid businessId, CancellationToken cancellationToken = default);
}
