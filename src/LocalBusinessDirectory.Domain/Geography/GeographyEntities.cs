using NetTopologySuite.Geometries;

namespace LocalBusinessDirectory.Domain.Geography;

/// <summary>Departamento de Colombia.</summary>
public class Department
{
    /// <summary>Código DANE de 2 dígitos.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Slug de la dirección pública.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Ubicación.</summary>
    public Point Location { get; set; } = null!;

    /// <summary>Municipios.</summary>
    public ICollection<Municipality> Municipalities { get; set; } = new List<Municipality>();
}

/// <summary>Municipio de Colombia.</summary>
public class Municipality
{
    /// <summary>Código DANE de 5 dígitos.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Código DIVIPOLA del departamento.</summary>
    public string DepartmentCode { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Slug de la dirección pública.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Tipo.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Ubicación.</summary>
    public Point Location { get; set; } = null!;

    /// <summary>Departamento.</summary>
    public Department Department { get; set; } = null!;
}

/// <summary>Utilidades geográficas WGS84 para Colombia.</summary>
public static class GeoPoint
{
    /// <summary>Sistema de referencia de las coordenadas.</summary>
    public const int Srid = 4326;

    // Incluye el archipiélago de San Andrés y el trapecio amazónico.
    /// <summary>Latitud mínima.</summary>
    public const double MinLatitude = -4.3;

    /// <summary>Latitud máxima.</summary>
    public const double MaxLatitude = 13.6;

    /// <summary>Longitud mínima.</summary>
    public const double MinLongitude = -82.0;

    /// <summary>Longitud máxima.</summary>
    public const double MaxLongitude = -66.8;

    /// <summary>Crea un punto geográfico.</summary>
    /// <param name="latitude">Latitud.</param>
    /// <param name="longitude">Longitud.</param>
    /// <returns>Los datos solicitados (<see cref="Point"/>).</returns>
    public static Point Create(double latitude, double longitude) =>
        new(longitude, latitude) { SRID = Srid };

    /// <summary>Indica si las coordenadas están en Colombia.</summary>
    /// <param name="latitude">Latitud.</param>
    /// <param name="longitude">Longitud.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool IsInColombia(double latitude, double longitude) =>
        latitude is >= MinLatitude and <= MaxLatitude &&
        longitude is >= MinLongitude and <= MaxLongitude;

    /// <summary>Distancia ortodrómica (haversine) en metros.</summary>
    /// <param name="lat1">Latitud del primer punto.</param>
    /// <param name="lng1">Longitud del primer punto.</param>
    /// <param name="lat2">Latitud del segundo punto.</param>
    /// <param name="lng2">Longitud del segundo punto.</param>
    /// <returns>El valor calculado.</returns>
    public static double DistanceMeters(double lat1, double lng1, double lat2, double lng2)
    {
        const double earthRadius = 6_371_008.8;
        static double Rad(double d) => d * Math.PI / 180d;
        var dLat = Rad(lat2 - lat1);
        var dLng = Rad(lng2 - lng1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return 2 * earthRadius * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }
}
