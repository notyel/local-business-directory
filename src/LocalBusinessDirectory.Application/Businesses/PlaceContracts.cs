using LocalBusinessDirectory.Application.Resources;
using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.Application.Businesses;

/// <summary>Campos editoriales de un lugar de interés (solo se usan cuando <see cref="BusinessInput.Kind"/> es Place).</summary>
public sealed class PlaceInput
{
    /// <summary>Tipo.</summary>
    [Display(Name = "Tipo de lugar")]
    public PlaceType Type { get; set; } = PlaceType.Landmark;

    /// <summary>Historia.</summary>
    [StringLength(8000, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LaHistoriaNoPuedeSuperar8000Caracteres))]
    [Display(Name = "Historia y contexto")]
    public string? History { get; set; }

    /// <summary>Información para visitantes.</summary>
    [StringLength(3000, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LaInformacionParaVisitantesNoPuedeSuperar3))]
    [Display(Name = "Información para visitantes")]
    public string? VisitorInfo { get; set; }

    /// <summary>Precio o condiciones de ingreso.</summary>
    [StringLength(500, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.Maximo500Caracteres))]
    [Display(Name = "Entradas y tarifas")]
    public string? Admission { get; set; }

    /// <summary>Duración sugerida de la visita.</summary>
    [StringLength(60, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.Maximo60Caracteres))]
    [Display(Name = "Duración sugerida")]
    public string? SuggestedDuration { get; set; }

    /// <summary>Mejor momento para visitar.</summary>
    [StringLength(200, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.Maximo200Caracteres))]
    [Display(Name = "Mejor momento para visitar")]
    public string? BestTimeToVisit { get; set; }

    /// <summary>Información de accesibilidad.</summary>
    [StringLength(1000, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.Maximo1000Caracteres))]
    [Display(Name = "Accesibilidad")]
    public string? Accessibility { get; set; }

    /// <summary>Beneficios, uno por línea.</summary>
    [StringLength(1500, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.Maximo1500Caracteres))]
    [Display(Name = "Características y servicios")]
    public string? FeaturesText { get; set; }

    /// <summary>Título para buscadores.</summary>
    [StringLength(70, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ElTituloSEONoPuedeSuperar70Caracteres))]
    [Display(Name = "Título SEO")]
    public string? SeoTitle { get; set; }

    /// <summary>Meta descripción.</summary>
    [StringLength(160, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LaMetaDescripcionNoPuedeSuperar160Caracteres))]
    [Display(Name = "Meta descripción SEO")]
    public string? SeoDescription { get; set; }

    /// <summary>Una característica por línea (o separadas por coma), sin duplicados.</summary>
    /// <param name="text">Texto.</param>
    /// <returns>Los elementos encontrados.</returns>
    public static List<string> ParseFeatures(string? text) =>
        (text ?? string.Empty)
            .Split(['\n', '\r', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(f => f.Length > 0)
            .Select(f => f.Length > PlaceProfile.MaxFeatureLength ? f[..PlaceProfile.MaxFeatureLength] : f)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(PlaceProfile.MaxFeatures)
            .ToList();
}

/// <summary>Nombres en español de los tipos de lugar (presentación y palabras clave de búsqueda).</summary>
public static class PlaceTypeNames
{
    /// <summary>Todos los valores.</summary>
    public static readonly IReadOnlyList<PlaceType> All = Enum.GetValues<PlaceType>();

    /// <summary>Nombre del tipo de lugar.</summary>
    /// <param name="type">Tipo.</param>
    /// <returns>El texto resultante.</returns>
    public static string Name(PlaceType type) => type switch
    {
        PlaceType.HistoricSite => "Sitio histórico",
        PlaceType.Monument => "Monumento",
        PlaceType.Museum => "Museo",
        PlaceType.ParkOrSquare => "Parque o plaza",
        PlaceType.Beach => "Playa",
        PlaceType.NaturalArea => "Área natural",
        PlaceType.Viewpoint => "Mirador",
        PlaceType.ReligiousSite => "Sitio religioso",
        PlaceType.CulturalSpace => "Espacio cultural",
        PlaceType.Landmark => "Lugar emblemático",
        _ => "Lugar de interés"
    };

    /// <summary>Tipo de schema.org más específico para los datos estructurados.</summary>
    /// <param name="type">Tipo.</param>
    /// <returns>El texto resultante.</returns>
    public static string SchemaType(PlaceType type) => type switch
    {
        PlaceType.HistoricSite or PlaceType.Monument or PlaceType.Landmark => "LandmarksOrHistoricalBuildings",
        PlaceType.Museum => "Museum",
        PlaceType.ParkOrSquare => "Park",
        PlaceType.Beach => "Beach",
        PlaceType.ReligiousSite => "PlaceOfWorship",
        _ => "TouristAttraction"
    };
}
