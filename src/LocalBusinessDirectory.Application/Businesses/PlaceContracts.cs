using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.Application.Businesses;

/// <summary>Campos editoriales de un lugar de interés (solo se usan cuando <see cref="BusinessInput.Kind"/> es Place).</summary>
public sealed class PlaceInput
{
    [Display(Name = "Tipo de lugar")]
    public PlaceType Type { get; set; } = PlaceType.Landmark;

    [StringLength(8000, ErrorMessage = "La historia no puede superar 8.000 caracteres.")]
    [Display(Name = "Historia y contexto")]
    public string? History { get; set; }

    [StringLength(3000, ErrorMessage = "La información para visitantes no puede superar 3.000 caracteres.")]
    [Display(Name = "Información para visitantes")]
    public string? VisitorInfo { get; set; }

    [StringLength(500, ErrorMessage = "Máximo 500 caracteres.")]
    [Display(Name = "Entradas y tarifas")]
    public string? Admission { get; set; }

    [StringLength(60, ErrorMessage = "Máximo 60 caracteres.")]
    [Display(Name = "Duración sugerida")]
    public string? SuggestedDuration { get; set; }

    [StringLength(200, ErrorMessage = "Máximo 200 caracteres.")]
    [Display(Name = "Mejor momento para visitar")]
    public string? BestTimeToVisit { get; set; }

    [StringLength(1000, ErrorMessage = "Máximo 1.000 caracteres.")]
    [Display(Name = "Accesibilidad")]
    public string? Accessibility { get; set; }

    [StringLength(1500, ErrorMessage = "Máximo 1.500 caracteres.")]
    [Display(Name = "Características y servicios")]
    public string? FeaturesText { get; set; }

    [StringLength(70, ErrorMessage = "El título SEO no puede superar 70 caracteres.")]
    [Display(Name = "Título SEO")]
    public string? SeoTitle { get; set; }

    [StringLength(160, ErrorMessage = "La meta descripción no puede superar 160 caracteres.")]
    [Display(Name = "Meta descripción SEO")]
    public string? SeoDescription { get; set; }

    /// <summary>Una característica por línea (o separadas por coma), sin duplicados.</summary>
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
    public static readonly IReadOnlyList<PlaceType> All = Enum.GetValues<PlaceType>();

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
