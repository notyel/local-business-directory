using System.ComponentModel.DataAnnotations;

namespace LocalBusinessDirectory.Mailing.Configuration;

/// <summary>Servidor SMTP. Misma forma que la sección <c>SmtpSettings</c> de Nakanaba, para compartir configuración.</summary>
public sealed class SmtpSettings
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "SmtpSettings";

    /// <summary>Vacío = sin SMTP (en desarrollo los correos se escriben como archivos .eml).</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>Puerto.</summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 465;

    /// <summary>Con <c>true</c>: TLS implícito en el puerto 465 y STARTTLS obligatorio en los demás.</summary>
    public bool EnableSsl { get; set; } = true;

    /// <summary>Usuario.</summary>
    public string User { get; set; } = string.Empty;

    /// <summary>Contraseña.</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Correo remitente.</summary>
    public string FromEmail { get; set; } = string.Empty;

    /// <summary>Nombre del remitente.</summary>
    [Required]
    public string FromName { get; set; } = "Nayuba";

    /// <summary>Límite de cada operación SMTP, en segundos.</summary>
    [Range(1, 600)]
    public int TimeoutSeconds { get; set; } = 30;
}

/// <summary>Datos de marca y contacto que aparecen en el diseño común de los correos.</summary>
public sealed class MailingSettings
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Mailing";

    /// <summary>Nombre del sitio.</summary>
    [Required]
    public string SiteName { get; set; } = "Nayuba";

    /// <summary>URL pública del sitio, sin barra final. Se usa en el logotipo, el pie y los enlaces legales.</summary>
    [Required]
    public string SiteUrl { get; set; } = "https://localhost:7006";

    /// <summary>Lema.</summary>
    public string Tagline { get; set; } = "Negocios, servicios y lugares de interés de Colombia";

    /// <summary>Zona horaria (identificador IANA) de las fechas que muestra el correo.</summary>
    [Required]
    public string TimeZoneId { get; set; } = "America/Bogota";

    /// <summary>Correo de contacto.</summary>
    [Required, EmailAddress]
    public string ContactEmail { get; set; } = "contacto@nayuba.co";

    /// <summary>Ruta de la política de privacidad.</summary>
    [Required]
    public string PrivacyPath { get; set; } = "/privacidad";

    /// <summary>Crédito del fabricante en el pie.</summary>
    public string MadeBy { get; set; } = "Nakanaba";

    /// <summary>Sitio del fabricante.</summary>
    public string MadeByUrl { get; set; } = "https://nakanaba.com";
}
