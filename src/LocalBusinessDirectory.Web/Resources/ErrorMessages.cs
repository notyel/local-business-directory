using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Web.Resources;

/// <summary>Mensajes de error y validación; los textos están en <c>ErrorMessages.resx</c>.</summary>
public static class ErrorMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Web.Resources.ErrorMessages", typeof(ErrorMessages).Assembly);

    /// <summary>«Correo inválido.»</summary>
    public static string CorreoInvalido => Get(nameof(CorreoInvalido));

    /// <summary>«El proveedor no devolvió una identidad válida.»</summary>
    public static string ElProveedorNoDevolvioUnaIdentidadValida => Get(nameof(ElProveedorNoDevolvioUnaIdentidadValida));

    /// <summary>«Falta 'Analytics:VisitorHashKey' (clave secreta para anonimizar visitantes). Ver docs/development/setup.md.»</summary>
    public static string FaltaAnalyticsVisitorHashKeyClaveSecretaParaAnonimizarVisitantes => Get(nameof(FaltaAnalyticsVisitorHashKeyClaveSecretaParaAnonimizarVisitantes));

    /// <summary>«Identidad inválida.»</summary>
    public static string IdentidadInvalida => Get(nameof(IdentidadInvalida));

    /// <summary>«Indexación terminada con {0} archivo(s) con errores. Revisa el detalle.»</summary>
    public static string IndexacionTerminadaConArchivoSConErroresRevisa => Get(nameof(IndexacionTerminadaConArchivoSConErroresRevisa));

    /// <summary>«Ingresa tu correo.»</summary>
    public static string IngresaTuCorreo => Get(nameof(IngresaTuCorreo));

    /// <summary>«La cadena de conexión 'ConnectionStrings:Default' no es válida: {0}»</summary>
    public static string LaCadenaDeConexionConnectionStringsDefaultNoEs => Get(nameof(LaCadenaDeConexionConnectionStringsDefaultNoEs));

    /// <summary>«La cadena de conexión 'ConnectionStrings:Default' no indica el servidor (Host).»</summary>
    public static string LaCadenaDeConexionConnectionStringsDefaultNoIndica => Get(nameof(LaCadenaDeConexionConnectionStringsDefaultNoIndica));

    /// <summary>«La hoja de estilo '{0}' del bundle no existe en wwwroot.»</summary>
    public static string LaHojaDeEstiloDelBundleNoExiste => Get(nameof(LaHojaDeEstiloDelBundleNoExiste));

    /// <summary>«No se pudo completar el inicio de sesión con el proveedor externo.»</summary>
    public static string NoSePudoCompletarElInicioDeSesion => Get(nameof(NoSePudoCompletarElInicioDeSesion));

    /// <summary>«No se pudo vincular la cuenta externa.»</summary>
    public static string NoSePudoVincularLaCuentaExterna => Get(nameof(NoSePudoVincularLaCuentaExterna));

    /// <summary>«Otra indexación está en curso. Intenta de nuevo en unos segundos.»</summary>
    public static string OtraIndexacionEstaEnCursoIntentaDeNuevo => Get(nameof(OtraIndexacionEstaEnCursoIntentaDeNuevo));

    /// <summary>«Puedes adjuntar hasta {0} fotos por reseña.»</summary>
    public static string PuedesAdjuntarHastaFotosPorResena => Get(nameof(PuedesAdjuntarHastaFotosPorResena));

    /// <summary>«Selecciona una imagen.»</summary>
    public static string SeleccionaUnaImagen => Get(nameof(SeleccionaUnaImagen));

    /// <summary>«Tu negocio quedó en revisión porque se parece a uno existente. Un administrador lo revisará pronto.»</summary>
    public static string TuNegocioQuedoEnRevisionPorqueSeParece => Get(nameof(TuNegocioQuedoEnRevisionPorqueSeParece));

    /// <summary>«Usuario no autenticado.»</summary>
    public static string UsuarioNoAutenticado => Get(nameof(UsuarioNoAutenticado));

    /// <summary>«Verifica tu correo electrónico para registrar un negocio. Revisa tu bandeja de entrada o solicita un nuevo enlace.»</summary>
    public static string VerificaTuCorreoElectronicoParaRegistrarUnNegocio => Get(nameof(VerificaTuCorreoElectronicoParaRegistrarUnNegocio));

    /// <summary>«Ya existe una cuenta con el correo {0}. Ingresa con tu contraseña y vincula {1} desde tu perfil.»</summary>
    public static string YaExisteUnaCuentaConElCorreoIngresa => Get(nameof(YaExisteUnaCuentaConElCorreoIngresa));

    /// <summary>«No existe el perfil del usuario autenticado.»</summary>
    public static string NoExisteElPerfilDelUsuario => Get(nameof(NoExisteElPerfilDelUsuario));

    /// <summary>«Configura el secreto de Authentication:{0}: hay un identificador de cliente sin su secreto.»</summary>
    public static string FaltaElSecretoDelProveedor => Get(nameof(FaltaElSecretoDelProveedor));

    /// <summary>«Falta la cadena de conexión 'ConnectionStrings:Default'. Configúrala con 'dotnet user-secrets --project src/LocalBusinessDirectory.Web set "ConnectionStrings:Default" "Host=...;Port=...;Database=...;Username=...;Password=..."' o con la variable de entorno ConnectionStrings__Default. Ver docs/development/setup.md.»</summary>
    public static string FaltaLaCadenaDeConexion => Get(nameof(FaltaLaCadenaDeConexion));

    /// <summary>Completa una plantilla de mensaje con sus valores.</summary>
    /// <param name="template">Plantilla con marcadores <c>{0}</c>, <c>{1}</c>…</param>
    /// <param name="args">Valores de los marcadores.</param>
    /// <returns>El mensaje listo para mostrar.</returns>
    public static string Format(string template, params object?[] args) => string.Format(CultureInfo.CurrentCulture, template, args);

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
