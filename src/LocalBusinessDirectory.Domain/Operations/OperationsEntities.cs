using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Operations;

public enum BusinessEventType
{
    View = 1,
    SearchImpression = 2,
    PhoneClick = 3,
    WhatsAppClick = 4,
    WebsiteClick = 5,
    EmailClick = 6,
    DirectionsClick = 7
}

public class BusinessEvent
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public BusinessEventType Type { get; set; }
    public string VisitorHash { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public DateTime OccurredAt { get; set; }
}

public enum EmailStatus
{
    Pending = 1,
    Sent = 2,
    Failed = 3
}

public class EmailMessage : Entity
{
    public const int MaxAttempts = 5;

    public string ToAddress { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
    public string TextBody { get; set; } = string.Empty;
    public EmailStatus Status { get; set; } = EmailStatus.Pending;
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTime NextAttemptAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }

    public void MarkSent(DateTime utcNow)
    {
        Status = EmailStatus.Sent;
        SentAt = utcNow;
        Attempts++;
        LastError = null;
    }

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
