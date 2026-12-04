using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Mailing.Resources;

/// <summary>Plantillas de los registros (logs) estructurados; los textos están en <c>LogMessages.resx</c>.</summary>
public static class LogMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Mailing.Resources.LogMessages", typeof(LogMessages).Assembly);

    /// <summary>«Correo {MessageId} enviado a {Count} destinatario(s).»</summary>
    public static string CorreoEnviadoADestinatarioS => Get(nameof(CorreoEnviadoADestinatarioS));

    /// <summary>«Error enviando el correo {MessageId} por SMTP ({Host}:{Port}).»</summary>
    public static string ErrorEnviandoElCorreoPorSMTP => Get(nameof(ErrorEnviandoElCorreoPorSMTP));

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
