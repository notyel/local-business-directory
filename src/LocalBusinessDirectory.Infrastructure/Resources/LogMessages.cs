using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Infrastructure.Resources;

/// <summary>Plantillas de los registros (logs) estructurados; los textos están en <c>LogMessages.resx</c>.</summary>
public static class LogMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Infrastructure.Resources.LogMessages", typeof(LogMessages).Assembly);

    /// <summary>«Blog indexado en {Elapsed} ms: {Added} nuevos, {Updated} actualizados, {Removed} eliminados, {Unchanged} sin cambios, {Errors} con errores.»</summary>
    public static string BlogIndexadoEnMsNuevosActualizadosEliminadosSin => Get(nameof(BlogIndexadoEnMsNuevosActualizadosEliminadosSin));

    /// <summary>«Error en el despachador de correo.»</summary>
    public static string ErrorEnElDespachadorDeCorreo => Get(nameof(ErrorEnElDespachadorDeCorreo));

    /// <summary>«Error en el mantenimiento programado.»</summary>
    public static string ErrorEnElMantenimientoProgramado => Get(nameof(ErrorEnElMantenimientoProgramado));

    /// <summary>«Fallo al enviar el correo {MessageId} (intento {Attempt}).»</summary>
    public static string FalloAlEnviarElCorreoIntento => Get(nameof(FalloAlEnviarElCorreoIntento));

    /// <summary>«Geografía DIVIPOLA cargada: {Count} municipios.»</summary>
    public static string GeografiaDIVIPOLACargadaMunicipios => Get(nameof(GeografiaDIVIPOLACargadaMunicipios));

    /// <summary>«Lugar de interés de ejemplo creado: {Name}»</summary>
    public static string LugarDeInteresDeEjemploCreado => Get(nameof(LugarDeInteresDeEjemploCreado));

    /// <summary>«No se pudo indexar el blog.»</summary>
    public static string NoSePudoIndexarElBlog => Get(nameof(NoSePudoIndexarElBlog));

    /// <summary>«Otra instancia está indexando el blog; se omite esta pasada.»</summary>
    public static string OtraInstanciaEstaIndexandoElBlogSeOmite => Get(nameof(OtraInstanciaEstaIndexandoElBlogSeOmite));

    /// <summary>«SmtpSettings:Host está vacío: el correo {MessageId} se guardó como .eml en {Directory} y no se envió.»</summary>
    public static string SmtpSettingsHostEstaVacioElCorreoSeGuardo => Get(nameof(SmtpSettingsHostEstaVacioElCorreoSeGuardo));

    /// <summary>«Correo {MessageId}»</summary>
    public static string AmbitoCorreo => Get(nameof(AmbitoCorreo));

    /// <summary>«Tarea {BackgroundTask}»</summary>
    public static string AmbitoTarea => Get(nameof(AmbitoTarea));

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
