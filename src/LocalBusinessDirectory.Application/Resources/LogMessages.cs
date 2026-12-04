using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Application.Resources;

/// <summary>Plantillas de los registros (logs) estructurados; los textos están en <c>LogMessages.resx</c>.</summary>
public static class LogMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Application.Resources.LogMessages", typeof(LogMessages).Assembly);

    /// <summary>«Cuenta {UserId} bloqueada temporalmente por intentos fallidos.»</summary>
    public static string CuentaBloqueadaTemporalmentePorIntentosFallidos => Get(nameof(CuentaBloqueadaTemporalmentePorIntentosFallidos));

    /// <summary>«Mantenimiento ejecutado: {@Report}»</summary>
    public static string MantenimientoEjecutado => Get(nameof(MantenimientoEjecutado));

    /// <summary>«Usuario {UserId} registrado.»</summary>
    public static string UsuarioRegistrado => Get(nameof(UsuarioRegistrado));

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
