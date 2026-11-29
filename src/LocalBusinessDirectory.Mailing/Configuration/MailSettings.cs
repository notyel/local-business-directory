namespace LocalBusinessDirectory.Mailing.Configuration;

/// <summary>Servidor SMTP. Misma forma que la sección <c>SmtpSettings</c> de Nakanaba, para compartir configuración.</summary>
public sealed class SmtpSettings
{
    public const string SectionName = "SmtpSettings";

    /// <summary>Vacío = sin SMTP (en desarrollo los correos se escriben como archivos .eml).</summary>
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 465;

    /// <summary>Con <c>true</c>: TLS implícito en el puerto 465 y STARTTLS obligatorio en los demás.</summary>
    public bool EnableSsl { get; set; } = true;

    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "Nayuba";

    /// <summary>Límite de cada operación SMTP, en segundos.</summary>
    public int TimeoutSeconds { get; set; } = 30;
}

/// <summary>Datos de marca y contacto que aparecen en el diseño común de los correos.</summary>
public sealed class MailingSettings
{
    public const string SectionName = "Mailing";

    public string SiteName { get; set; } = "Nayuba";

    /// <summary>URL pública del sitio, sin barra final. Se usa en el logotipo, el pie y los enlaces legales.</summary>
    public string SiteUrl { get; set; } = "https://localhost:7006";

    public string Tagline { get; set; } = "Negocios, servicios y lugares de interés de Colombia";
    public string ContactEmail { get; set; } = "contacto@nayuba.co";
    public string PrivacyPath { get; set; } = "/privacidad";

    /// <summary>Crédito del fabricante en el pie.</summary>
    public string MadeBy { get; set; } = "Nakanaba";
    public string MadeByUrl { get; set; } = "https://nakanaba.com";
}
