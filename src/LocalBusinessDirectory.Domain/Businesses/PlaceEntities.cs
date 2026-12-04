namespace LocalBusinessDirectory.Domain.Businesses;

/// <summary>
/// Tipo de ficha publicada. Un <see cref="ListingKind.Business"/> es un comercio con propietario, planes y destacados;
/// un <see cref="ListingKind.Place"/> es un lugar de interés (monumento, plaza, playa…) sin propietario comercial,
/// gestionado por administradores y con un perfil editorial propio (<see cref="PlaceProfile"/>).
/// </summary>
public enum ListingKind
{
    /// <summary>Negocio.</summary>
    Business = 1,

    /// <summary>Lugar de interés.</summary>
    Place = 2
}

/// <summary>Tipo de lugar de interés.</summary>
public enum PlaceType
{
    /// <summary>Sitio histórico.</summary>
    HistoricSite = 1,

    /// <summary>Monumento.</summary>
    Monument = 2,

    /// <summary>Museo.</summary>
    Museum = 3,

    /// <summary>Parque o plaza.</summary>
    ParkOrSquare = 4,

    /// <summary>Playa.</summary>
    Beach = 5,

    /// <summary>Área natural.</summary>
    NaturalArea = 6,

    /// <summary>Mirador.</summary>
    Viewpoint = 7,

    /// <summary>Sitio religioso.</summary>
    ReligiousSite = 8,

    /// <summary>Espacio cultural.</summary>
    CulturalSpace = 9,

    /// <summary>Lugar emblemático.</summary>
    Landmark = 10,

    /// <summary>Otro.</summary>
    Other = 99
}

/// <summary>Información editorial exclusiva de los lugares de interés (relación 1:1 con la ficha).</summary>
public class PlaceProfile
{
    /// <summary>Máximo de beneficios.</summary>
    public const int MaxFeatures = 20;

    /// <summary>Longitud máxima de cada beneficio.</summary>
    public const int MaxFeatureLength = 60;

    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Tipo.</summary>
    public PlaceType Type { get; set; } = PlaceType.Landmark;

    /// <summary>Historia o contexto del lugar (texto largo, indexado para búsqueda).</summary>
    public string? History { get; set; }

    /// <summary>Recomendaciones e información práctica para la visita.</summary>
    public string? VisitorInfo { get; set; }

    /// <summary>Tarifas o condiciones de acceso ("Entrada libre", "Tarifa general…").</summary>
    public string? Admission { get; set; }

    /// <summary>Duración sugerida de la visita.</summary>
    public string? SuggestedDuration { get; set; }

    /// <summary>Mejor momento para visitar.</summary>
    public string? BestTimeToVisit { get; set; }

    /// <summary>Información de accesibilidad.</summary>
    public string? Accessibility { get; set; }

    /// <summary>Características y servicios disponibles (miradores, guías, baños, parqueadero…).</summary>
    public List<string> Features { get; set; } = [];

    /// <summary>Título SEO propio (si es nulo se genera a partir del nombre y la ciudad).</summary>
    public string? SeoTitle { get; set; }

    /// <summary>Meta descripción SEO propia (si es nula se usa la descripción corta).</summary>
    public string? SeoDescription { get; set; }
}
