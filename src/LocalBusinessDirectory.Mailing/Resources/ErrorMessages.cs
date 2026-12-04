using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Mailing.Resources;

/// <summary>Mensajes de error y validación; los textos están en <c>ErrorMessages.resx</c>.</summary>
public static class ErrorMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Mailing.Resources.ErrorMessages", typeof(ErrorMessages).Assembly);

    /// <summary>«El correo {0} no está registrado en MailFactory.»</summary>
    public static string ElCorreoNoEstaRegistradoEnMailFactory => Get(nameof(ElCorreoNoEstaRegistradoEnMailFactory));

    /// <summary>«El correo no tiene destinatarios.»</summary>
    public static string ElCorreoNoTieneDestinatarios => Get(nameof(ElCorreoNoTieneDestinatarios));

    /// <summary>«No existe la imagen de correo '{0}'.»</summary>
    public static string NoExisteLaImagenDeCorreo => Get(nameof(NoExisteLaImagenDeCorreo));

    /// <summary>«No existe la plantilla de correo '{0}'.»</summary>
    public static string NoExisteLaPlantillaDeCorreo => Get(nameof(NoExisteLaPlantillaDeCorreo));

    /// <summary>«No hay servidor SMTP configurado (SmtpSettings:Host).»</summary>
    public static string NoHayServidorSMTPConfiguradoSmtpSettingsHost => Get(nameof(NoHayServidorSMTPConfiguradoSmtpSettingsHost));

    /// <summary>Completa una plantilla de mensaje con sus valores.</summary>
    /// <param name="template">Plantilla con marcadores <c>{0}</c>, <c>{1}</c>…</param>
    /// <param name="args">Valores de los marcadores.</param>
    /// <returns>El mensaje listo para mostrar.</returns>
    public static string Format(string template, params object?[] args) => string.Format(CultureInfo.CurrentCulture, template, args);

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
