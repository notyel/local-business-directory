using LocalBusinessDirectory.Application.Geography;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>País disponible para explorar. La geografía (DIVIPOLA) hoy solo cubre Colombia.</summary>
/// <param name="Code">Código.</param>
/// <param name="Name">Nombre.</param>
public sealed record SupportedCountry(string Code, string Name);

/// <summary>Países disponibles en el directorio.</summary>
public static class Countries
{
    /// <summary>Colombia.</summary>
    public static readonly SupportedCountry Colombia = new("CO", "Colombia");

    /// <summary>Países habilitados en el selector. Para agregar uno se requiere su geografía en la base de datos.</summary>
    public static readonly IReadOnlyList<SupportedCountry> Supported = [Colombia];
}

/// <summary>
/// Ciudad elegida por el visitante (cookie <c>nayuba_ubicacion</c> con el código DIVIPOLA del municipio).
/// Se usa como contexto inicial de búsqueda; nunca filtra resultados sin que el formulario lo envíe.
/// </summary>
/// <param name="accessor">Dependencia <see cref="IHttpContextAccessor"/>.</param>
/// <param name="geography">Dependencia <see cref="IGeographyService"/>.</param>
public sealed class UserLocation(IHttpContextAccessor accessor, IGeographyService geography) : IUserLocation
{
    private readonly IHttpContextAccessor _accessor = accessor ?? throw new ArgumentNullException(nameof(accessor));
    private readonly IGeographyService _geography = geography ?? throw new ArgumentNullException(nameof(geography));

    /// <summary>Nombre de la cookie.</summary>
    public const string CookieName = "nayuba_ubicacion";
    private MunicipalityDto? cached;
    private bool loaded;

    /// <inheritdoc />
    public SupportedCountry Country => Countries.Colombia;

    /// <inheritdoc />
    public async Task<MunicipalityDto?> GetCityAsync(CancellationToken cancellationToken = default)
    {
        if (loaded)
        {
            return cached;
        }

        loaded = true;
        var code = _accessor.HttpContext?.Request.Cookies[CookieName];
        cached = code is { Length: 5 } && code.All(char.IsAsciiDigit) ? await _geography.GetMunicipalityAsync(code, cancellationToken) : null;
        return cached;
    }

    /// <summary>Guarda el municipio en la cookie.</summary>
    /// <param name="response">Respuesta HTTP.</param>
    /// <param name="municipalityCode">Código DIVIPOLA del municipio.</param>
    public static void Save(HttpResponse response, string? municipalityCode)
    {
        if (string.IsNullOrEmpty(municipalityCode))
        {
            response.Cookies.Delete(CookieName);
            return;
        }

        response.Cookies.Append(CookieName, municipalityCode, new CookieOptions
        {
            MaxAge = TimeSpan.FromDays(365),
            HttpOnly = false, // la lee y actualiza el selector de ciudad en el navegador
            Secure = true,
            SameSite = SameSiteMode.Lax,
            IsEssential = true
        });
    }
}
