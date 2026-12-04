using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Infrastructure.Resources;

/// <summary>Mensajes de error y validación; los textos están en <c>ErrorMessages.resx</c>.</summary>
public static class ErrorMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Infrastructure.Resources.ErrorMessages", typeof(ErrorMessages).Assembly);

    /// <summary>«Configure ConnectionStrings:Default.»</summary>
    public static string ConfigureConnectionStringsDefault => Get(nameof(ConfigureConnectionStringsDefault));

    /// <summary>«El archivo debe empezar con el front matter entre líneas '---'.»</summary>
    public static string ElArchivoDebeEmpezarConElFrontMatter => Get(nameof(ElArchivoDebeEmpezarConElFrontMatter));

    /// <summary>«El archivo '{0}' debe llamarse MM-DD-slug.md (por ejemplo 08-29-mi-articulo.md).»</summary>
    public static string ElArchivoDebeLlamarseMMDDSlugMd => Get(nameof(ElArchivoDebeLlamarseMMDDSlugMd));

    /// <summary>«El front matter no es YAML válido (línea {0}): {1}»</summary>
    public static string ElFrontMatterNoEsYAMLValidoLinea => Get(nameof(ElFrontMatterNoEsYAMLValidoLinea));

    /// <summary>«El front matter no se cierra con una línea '---'.»</summary>
    public static string ElFrontMatterNoSeCierraConUna => Get(nameof(ElFrontMatterNoSeCierraConUna));

    /// <summary>«El nombre del archivo '{0}' no es un slug válido (minúsculas, números y guiones).»</summary>
    public static string ElNombreDelArchivoNoEsUnSlug => Get(nameof(ElNombreDelArchivoNoEsUnSlug));

    /// <summary>«El slug '{0}' no es válido: use minúsculas sin tildes, números y guiones.»</summary>
    public static string ElSlugNoEsValidoUseMinusculasSin => Get(nameof(ElSlugNoEsValidoUseMinusculasSin));

    /// <summary>«{0}: el slug '{1}' ya lo usa {2}.»</summary>
    public static string ElSlugYaLoUsa => Get(nameof(ElSlugYaLoUsa));

    /// <summary>«El título supera {0} caracteres.»</summary>
    public static string ElTituloSuperaCaracteres => Get(nameof(ElTituloSuperaCaracteres));

    /// <summary>«Falta el nombre (name) del autor.»</summary>
    public static string FaltaElNombreNameDelAutor => Get(nameof(FaltaElNombreNameDelAutor));

    /// <summary>«Falta el título (title) en el front matter.»</summary>
    public static string FaltaElTituloTitleEnElFrontMatter => Get(nameof(FaltaElTituloTitleEnElFrontMatter));

    /// <summary>«Falta la descripción (description) en el front matter.»</summary>
    public static string FaltaLaDescripcionDescriptionEnElFrontMatter => Get(nameof(FaltaLaDescripcionDescriptionEnElFrontMatter));

    /// <summary>«Falta la fecha (date) y el nombre del archivo no la trae (MM-DD-slug.md).»</summary>
    public static string FaltaLaFechaDateYElNombreDel => Get(nameof(FaltaLaFechaDateYElNombreDel));

    /// <summary>«La descripción supera {0} caracteres.»</summary>
    public static string LaDescripcionSuperaCaracteres => Get(nameof(LaDescripcionSuperaCaracteres));

    /// <summary>«La fecha de actualización '{0}' no es válida.»</summary>
    public static string LaFechaDeActualizacionNoEsValida => Get(nameof(LaFechaDeActualizacionNoEsValida));

    /// <summary>«La fecha '{0}' no es válida (use AAAA-MM-DD).»</summary>
    public static string LaFechaNoEsValidaUseAAAAMM => Get(nameof(LaFechaNoEsValidaUseAAAAMM));

    /// <summary>«No existe un plan predeterminado. Ejecute la semilla de la base de datos.»</summary>
    public static string NoExisteUnPlanPredeterminadoEjecuteLaSemilla => Get(nameof(NoExisteUnPlanPredeterminadoEjecuteLaSemilla));

    /// <summary>«No se encontró el recurso divipola.json.»</summary>
    public static string NoSeEncontroElRecursoDivipolaJson => Get(nameof(NoSeEncontroElRecursoDivipolaJson));

    /// <summary>«Ruta de almacenamiento inválida.»</summary>
    public static string RutaDeAlmacenamientoInvalida => Get(nameof(RutaDeAlmacenamientoInvalida));

    /// <summary>«Solo para consultas LINQ.»</summary>
    public static string SoloParaConsultasLINQ => Get(nameof(SoloParaConsultasLINQ));

    /// <summary>Completa una plantilla de mensaje con sus valores.</summary>
    /// <param name="template">Plantilla con marcadores <c>{0}</c>, <c>{1}</c>…</param>
    /// <param name="args">Valores de los marcadores.</param>
    /// <returns>El mensaje listo para mostrar.</returns>
    public static string Format(string template, params object?[] args) => string.Format(CultureInfo.CurrentCulture, template, args);

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
