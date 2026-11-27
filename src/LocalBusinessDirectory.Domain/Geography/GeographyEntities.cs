using NetTopologySuite.Geometries;

namespace LocalBusinessDirectory.Domain.Geography;

public class Department
{
    /// <summary>Código DANE de 2 dígitos.</summary>
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public Point Location { get; set; } = null!;
    public ICollection<Municipality> Municipalities { get; set; } = new List<Municipality>();
}

public class Municipality
{
    /// <summary>Código DANE de 5 dígitos.</summary>
    public string Code { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public Point Location { get; set; } = null!;
    public Department Department { get; set; } = null!;
}

/// <summary>Utilidades geográficas WGS84 para Colombia.</summary>
public static class GeoPoint
{
    public const int Srid = 4326;

    // Incluye el archipiélago de San Andrés y el trapecio amazónico.
    public const double MinLatitude = -4.3;
    public const double MaxLatitude = 13.6;
    public const double MinLongitude = -82.0;
    public const double MaxLongitude = -66.8;

    public static Point Create(double latitude, double longitude) =>
        new(longitude, latitude) { SRID = Srid };

    public static bool IsInColombia(double latitude, double longitude) =>
        latitude is >= MinLatitude and <= MaxLatitude &&
        longitude is >= MinLongitude and <= MaxLongitude;

    /// <summary>Distancia ortodrómica (haversine) en metros.</summary>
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
