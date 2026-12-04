namespace LocalBusinessDirectory.Mailing.Abstractions;

/// <summary>Correos transaccionales de Nayuba. Cada tipo tiene su asunto y plantilla registrados en <see cref="IMailFactory"/>.</summary>
public enum MailType
{
    /// <summary>Enlace para confirmar el correo de una cuenta nueva.</summary>
    VerifyEmail,

    /// <summary>Enlace para restablecer la contraseña.</summary>
    PasswordReset,

    /// <summary>Aviso de seguridad: la contraseña cambió y se cerraron las demás sesiones.</summary>
    PasswordChanged,

    /// <summary>Al propietario: su negocio o lugar recibió una reseña.</summary>
    NewReview,

    /// <summary>Al propietario: un administrador aprobó y publicó su ficha.</summary>
    BusinessApproved,

    /// <summary>Al propietario: un administrador suspendió su ficha.</summary>
    BusinessSuspended,

    /// <summary>A quien reclamó una ficha: la reclamación fue aprobada.</summary>
    ClaimApproved,

    /// <summary>A quien reclamó una ficha: la reclamación fue rechazada.</summary>
    ClaimRejected,

    /// <summary>Al propietario anterior: la administración pasó a su dueño verificado.</summary>
    OwnershipTransferred,

    /// <summary>Orden de pago creada, con instrucciones de transferencia.</summary>
    OrderCreated,

    /// <summary>Pago confirmado: el plan o destacado ya está activo.</summary>
    OrderPaid,

    /// <summary>El plan de un negocio vence pronto.</summary>
    SubscriptionExpiring
}

/// <summary>
/// Tono visual del correo: color de la franja superior y del ícono de la cabecera.
/// Equivale a los <c>BannerType</c> de Nakanaba, pero sin imágenes externas (muchos clientes de correo las bloquean).
/// </summary>
public enum MailTone
{
    /// <summary>Amarillo Nayuba: bienvenida, enlaces de acción, novedades.</summary>
    Brand,

    /// <summary>Verde: algo salió bien (publicación, pago, aprobación).</summary>
    Success,

    /// <summary>Ámbar oscuro: algo requiere atención pronto (vencimientos).</summary>
    Warning,

    /// <summary>Rojo: seguridad o suspensión.</summary>
    Alert
}

/// <summary>Configuración de un tipo de correo: asunto y texto previo (admiten marcadores), plantilla del cuerpo y tono.</summary>
public sealed class MailConfig
{
    /// <summary>Asunto.</summary>
    public required string Subject { get; init; }

    /// <summary>Ruta relativa dentro de <c>Templates/</c>, por ejemplo <c>Identity/VerifyEmail.html</c>.</summary>
    public required string TemplateName { get; init; }

    /// <summary>Tono visual.</summary>
    public MailTone Tone { get; init; } = MailTone.Brand;

    /// <summary>Texto que los clientes de correo muestran junto al asunto en la bandeja de entrada.</summary>
    public string Preheader { get; init; } = string.Empty;
}
