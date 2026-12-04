using LocalBusinessDirectory.Application.Geography;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Ubicación elegida por el visitante.</summary>
public interface IUserLocation
{
    /// <summary>País en el que navega.</summary>
    SupportedCountry Country { get; }

    /// <summary>Obtiene el municipio guardado en la cookie del visitante.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El municipio, o <c>null</c> si no ha elegido ninguno.</returns>
    Task<MunicipalityDto?> GetCityAsync(CancellationToken cancellationToken = default);
}
