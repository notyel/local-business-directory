using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Domain.Resources;

/// <summary>Mensajes de error y validación; los textos están en <c>ErrorMessages.resx</c>.</summary>
public static class ErrorMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Domain.Resources.ErrorMessages", typeof(ErrorMessages).Assembly);

    /// <summary>«{0}: la hora de cierre debe ser distinta de la de apertura.»</summary>
    public static string LaHoraDeCierreDebeSerDistintaDe => Get(nameof(LaHoraDeCierreDebeSerDistintaDe));

    /// <summary>«{0}: los intervalos no pueden solaparse.»</summary>
    public static string LosIntervalosNoPuedenSolaparse => Get(nameof(LosIntervalosNoPuedenSolaparse));

    /// <summary>«{0}: máximo {1} intervalos por día.»</summary>
    public static string MaximoIntervalosPorDia => Get(nameof(MaximoIntervalosPorDia));

    /// <summary>«{0}: solo el último intervalo del día puede terminar después de medianoche.»</summary>
    public static string SoloElUltimoIntervaloDelDiaPuedeTerminar => Get(nameof(SoloElUltimoIntervaloDelDiaPuedeTerminar));

    /// <summary>Completa una plantilla de mensaje con sus valores.</summary>
    /// <param name="template">Plantilla con marcadores <c>{0}</c>, <c>{1}</c>…</param>
    /// <param name="args">Valores de los marcadores.</param>
    /// <returns>El mensaje listo para mostrar.</returns>
    public static string Format(string template, params object?[] args) => string.Format(CultureInfo.CurrentCulture, template, args);

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
