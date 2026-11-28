namespace LocalBusinessDirectory.Domain.Businesses;

/// <summary>
/// Tipo de ficha publicada. Un <see cref="ListingKind.Business"/> es un comercio con propietario, planes y destacados;
/// un <see cref="ListingKind.Place"/> es un lugar de interés (monumento, plaza, playa…) sin propietario comercial,
/// gestionado por administradores y con un perfil editorial propio (<see cref="PlaceProfile"/>).
/// </summary>
public enum ListingKind
{
    Business = 1,
    Place = 2
}

public enum PlaceType
{
    HistoricSite = 1,
    Monument = 2,
    Museum = 3,
    ParkOrSquare = 4,
    Beach = 5,
    NaturalArea = 6,
    Viewpoint = 7,
    ReligiousSite = 8,
    CulturalSpace = 9,
    Landmark = 10,
    Other = 99
}

/// <summary>Información editorial exclusiva de los lugares de interés (relación 1:1 con la ficha).</summary>
public class PlaceProfile
{
    public const int MaxFeatures = 20;
    public const int MaxFeatureLength = 60;

    public Guid BusinessId { get; set; }
    public PlaceType Type { get; set; } = PlaceType.Landmark;

    /// <summary>Historia o contexto del lugar (texto largo, indexado para búsqueda).</summary>
    public string? History { get; set; }

    /// <summary>Recomendaciones e información práctica para la visita.</summary>
    public string? VisitorInfo { get; set; }

    /// <summary>Tarifas o condiciones de acceso ("Entrada libre", "Tarifa general…").</summary>
    public string? Admission { get; set; }

    public string? SuggestedDuration { get; set; }
    public string? BestTimeToVisit { get; set; }
    public string? Accessibility { get; set; }

    /// <summary>Características y servicios disponibles (miradores, guías, baños, parqueadero…).</summary>
    public List<string> Features { get; set; } = [];

    /// <summary>Título SEO propio (si es nulo se genera a partir del nombre y la ciudad).</summary>
    public string? SeoTitle { get; set; }

    /// <summary>Meta descripción SEO propia (si es nula se usa la descripción corta).</summary>
    public string? SeoDescription { get; set; }
}
