using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Web.Resources;

/// <summary>Plantillas de los registros (logs) estructurados; los textos están en <c>LogMessages.resx</c>.</summary>
public static class LogMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Web.Resources.LogMessages", typeof(LogMessages).Assembly);

    /// <summary>«Conflicto de concurrencia en {Method} {Path}.»</summary>
    public static string ConflictoDeConcurrenciaEn => Get(nameof(ConflictoDeConcurrenciaEn));

    /// <summary>«Error al detener Tailwind.»</summary>
    public static string ErrorAlDetenerTailwind => Get(nameof(ErrorAlDetenerTailwind));

    /// <summary>«Error no controlado en {Path}»</summary>
    public static string ErrorNoControladoEn => Get(nameof(ErrorNoControladoEn));

    /// <summary>«No se pudo iniciar 'npm run watch:css'.»</summary>
    public static string NoSePudoIniciarNpmRunWatchCss => Get(nameof(NoSePudoIniciarNpmRunWatchCss));

    /// <summary>«Tailwind en modo watch (Styles/app.css y Styles/features → wwwroot/css).»</summary>
    public static string TailwindEnModoWatchStylesAppCssY => Get(nameof(TailwindEnModoWatchStylesAppCssY));

    /// <summary>«Tailwind no se vigila: falta node_modules (ejecuta 'npm install' en {Root}).»</summary>
    public static string TailwindNoSeVigilaFaltaNodeModulesEjecuta => Get(nameof(TailwindNoSeVigilaFaltaNodeModulesEjecuta));

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
