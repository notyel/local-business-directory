using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Operations;

/// <summary>Tipo de evento de estadísticas.</summary>
public enum BusinessEventType
{
    /// <summary>Visita a la ficha.</summary>
    View = 1,

    /// <summary>Aparición en resultados.</summary>
    SearchImpression = 2,

    /// <summary>Clic en el teléfono.</summary>
    PhoneClick = 3,

    /// <summary>Clic en WhatsApp.</summary>
    WhatsAppClick = 4,

    /// <summary>Clic en el sitio web.</summary>
    WebsiteClick = 5,

    /// <summary>Clic en el correo.</summary>
    EmailClick = 6,

    /// <summary>Clic en cómo llegar.</summary>
    DirectionsClick = 7
}

/// <summary>Evento de estadísticas de un negocio.</summary>
public class BusinessEvent
{
    /// <summary>Identificador.</summary>
    public long Id { get; set; }

    /// <summary>Identificador del negocio.</summary>
    public Guid BusinessId { get; set; }

    /// <summary>Tipo.</summary>
    public BusinessEventType Type { get; set; }

    /// <summary>Huella anónima del visitante.</summary>
    public string VisitorHash { get; set; } = string.Empty;

    /// <summary>Identificador del usuario.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Momento en que ocurrió (UTC).</summary>
    public DateTime OccurredAt { get; set; }
}

/// <summary>Estado de un correo.</summary>
public enum EmailStatus
{
    /// <summary>Pendiente de envío.</summary>
    Pending = 1,

    /// <summary>Enviado.</summary>
    Sent = 2,

    /// <summary>Fallido tras agotar los intentos.</summary>
    Failed = 3
}

/// <summary>Correo de la bandeja de salida.</summary>
public class EmailMessage : Entity
{
    /// <summary>Máximo de intentos.</summary>
    public const int MaxAttempts = 5;

    /// <summary>Correo del destinatario.</summary>
    public string ToAddress { get; set; } = string.Empty;

    /// <summary>Asunto.</summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>Cuerpo en HTML.</summary>
    public string HtmlBody { get; set; } = string.Empty;

    /// <summary>Cuerpo en texto plano.</summary>
    public string TextBody { get; set; } = string.Empty;

    /// <summary>Estado.</summary>
    public EmailStatus Status { get; set; } = EmailStatus.Pending;

    /// <summary>Intentos realizados.</summary>
    public int Attempts { get; set; }

    /// <summary>Último error.</summary>
    public string? LastError { get; set; }

    /// <summary>Próximo intento (UTC).</summary>
    public DateTime NextAttemptAt { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Momento del envío (UTC).</summary>
    public DateTime? SentAt { get; set; }

    /// <summary>Marca el correo como enviado.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    public void MarkSent(DateTime utcNow)
    {
        Status = EmailStatus.Sent;
        SentAt = utcNow;
        Attempts++;
        LastError = null;
    }

    /// <summary>Registra un intento fallido y programa el siguiente.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="error">Error.</param>
    public void MarkFailedAttempt(DateTime utcNow, string error)
    {
        Attempts++;
        LastError = error.Length > 2000 ? error[..2000] : error;
        if (Attempts >= MaxAttempts)
        {
            Status = EmailStatus.Failed;
            return;
        }

        // Reintento exponencial: 1, 2, 4, 8 minutos.
        NextAttemptAt = utcNow.AddMinutes(Math.Pow(2, Attempts - 1));
    }
}
