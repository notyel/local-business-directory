using System.Net.Mail;
using System.Text.Encodings.Web;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Operations;

namespace LocalBusinessDirectory.Application.Notifications;

public sealed record EmailContent(string Subject, string HtmlBody, string TextBody);

public interface IEmailRepository : IRepository<EmailMessage>
{
    Task<IReadOnlyList<EmailMessage>> GetDueAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default);
}

/// <summary>Encola correos en el outbox; se confirman con la unidad de trabajo del caso de uso.</summary>
public interface IEmailQueue
{
    void Enqueue(string toAddress, EmailContent content);
}

public sealed class EmailQueue(IEmailRepository repository, IClock clock) : IEmailQueue
{
    public void Enqueue(string toAddress, EmailContent content)
    {
        if (!IsValidAddress(toAddress))
        {
            throw new ArgumentException("Dirección de correo inválida.", nameof(toAddress));
        }

        var now = clock.UtcNow;
        repository.Add(new EmailMessage
        {
            ToAddress = toAddress.Trim(),
            Subject = content.Subject,
            HtmlBody = content.HtmlBody,
            TextBody = content.TextBody,
            CreatedAt = now,
            NextAttemptAt = now
        });
    }

    public static bool IsValidAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address) || address.Length > 254)
        {
            return false;
        }

        return MailAddress.TryCreate(address.Trim(), out var parsed) && parsed.Address == address.Trim() && parsed.Host.Contains('.');
    }
}

/// <summary>Transporte de correo (SMTP o archivos en desarrollo).</summary>
public interface IEmailTransport
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

/// <summary>Plantillas de correo transaccional. Todo dato dinámico se codifica en HTML.</summary>
public static class EmailTemplates
{
    public const string SiteName = "Directorio Comercial de Colombia";

    private static readonly HtmlEncoder Html = HtmlEncoder.Default;

    public static EmailContent VerifyEmail(string displayName, string link) => Build(
        "Confirma tu correo electrónico",
        $"Hola {displayName},",
        ["Gracias por registrarte. Confirma tu correo para registrar negocios y escribir reseñas.", "El enlace vence en 24 horas."],
        ("Confirmar correo", link));

    public static EmailContent PasswordReset(string displayName, string link) => Build(
        "Restablece tu contraseña",
        $"Hola {displayName},",
        ["Recibimos una solicitud para restablecer tu contraseña. El enlace vence en 1 hora.", "Si no fuiste tú, ignora este mensaje: tu contraseña no cambiará."],
        ("Restablecer contraseña", link));

    public static EmailContent PasswordChanged(string displayName) => Build(
        "Tu contraseña cambió",
        $"Hola {displayName},",
        ["La contraseña de tu cuenta se actualizó y se cerraron tus otras sesiones.", "Si no realizaste este cambio, restablece tu contraseña de inmediato."],
        null);

    public static EmailContent NewReview(string ownerName, string businessName, int rating, string link) => Build(
        $"Nueva reseña para {businessName}",
        $"Hola {ownerName},",
        [$"Tu negocio {businessName} recibió una nueva reseña de {rating} estrella(s)."],
        ("Ver reseña", link));

    public static EmailContent BusinessSuspended(string ownerName, string businessName, string reason) => Build(
        $"Tu negocio {businessName} fue suspendido",
        $"Hola {ownerName},",
        [$"Un administrador suspendió la publicación de {businessName}.", $"Motivo: {reason}", "Si crees que es un error, responde a este correo."],
        null);

    public static EmailContent BusinessApproved(string ownerName, string businessName, string link) => Build(
        $"{businessName} ya está publicado",
        $"Hola {ownerName},",
        [$"Revisamos tu negocio {businessName} y ya es visible en el directorio."],
        ("Ver ficha", link));

    public static EmailContent ClaimResolved(string name, string businessName, bool approved, string? note, string link) => Build(
        approved ? $"Reclamación aprobada: {businessName}" : $"Reclamación rechazada: {businessName}",
        $"Hola {name},",
        approved
            ? [$"Aprobamos tu solicitud. Ahora administras {businessName}.", note is null ? "" : $"Nota: {note}"]
            : [$"No pudimos aprobar tu solicitud sobre {businessName}.", note is null ? "" : $"Motivo: {note}"],
        approved ? ("Administrar negocio", link) : null);

    public static EmailContent OwnershipTransferred(string name, string businessName) => Build(
        $"Cambio de propietario: {businessName}",
        $"Hola {name},",
        [$"Tras una verificación administrativa, la administración de {businessName} se transfirió a su propietario verificado."],
        null);

    public static EmailContent OrderCreated(string name, string orderNumber, string description, long amountCop, string paymentInstructions, string link) => Build(
        $"Orden {orderNumber} creada",
        $"Hola {name},",
        [$"Creamos la orden {orderNumber}: {description}.", $"Valor: {FormatCop(amountCop)}.", $"Instrucciones de pago: {paymentInstructions}", $"Incluye el número {orderNumber} como referencia del pago."],
        ("Ver mis pagos", link));

    public static EmailContent OrderPaid(string name, string orderNumber, string description, string link) => Build(
        $"Pago confirmado {orderNumber}",
        $"Hola {name},",
        [$"Confirmamos el pago de la orden {orderNumber} ({description}). El servicio ya está activo."],
        ("Ver mis pagos", link));

    public static EmailContent SubscriptionExpiring(string name, string businessName, string planName, DateTime endsAtLocal, string link) => Build(
        $"Tu plan {planName} vence pronto",
        $"Hola {name},",
        [$"El plan {planName} de {businessName} vence el {endsAtLocal:dd/MM/yyyy}.", "Renuévalo para conservar sus beneficios."],
        ("Renovar plan", link));

    public static string FormatCop(long amount) =>
        "$ " + amount.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("es-CO")) + " COP";

    private static EmailContent Build(string subject, string greeting, IReadOnlyList<string> paragraphs, (string Text, string Url)? action)
    {
        var lines = paragraphs.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        var htmlParagraphs = string.Concat(lines.Select(p => $"<p style=\"margin:0 0 12px\">{Html.Encode(p)}</p>"));
        var button = action is { } a
            ? $"<p style=\"margin:24px 0\"><a href=\"{Html.Encode(a.Url)}\" style=\"background:#0f766e;color:#ffffff;padding:12px 20px;border-radius:8px;text-decoration:none;font-weight:600\">{Html.Encode(a.Text)}</a></p><p style=\"font-size:12px;color:#64748b\">Si el botón no funciona copia este enlace: {Html.Encode(a.Url)}</p>"
            : string.Empty;

        var html = $"""
            <!DOCTYPE html>
            <html lang="es"><body style="margin:0;background:#f1f5f9;font-family:Arial,Helvetica,sans-serif;color:#0f172a">
            <div style="max-width:560px;margin:0 auto;padding:24px">
            <div style="background:#ffffff;border-radius:12px;padding:32px">
            <h1 style="font-size:20px;margin:0 0 16px">{Html.Encode(subject)}</h1>
            <p style="margin:0 0 12px">{Html.Encode(greeting)}</p>
            {htmlParagraphs}{button}
            </div>
            <p style="font-size:12px;color:#64748b;text-align:center;margin-top:16px">{Html.Encode(SiteName)}</p>
            </div></body></html>
            """;

        var text = string.Join("\n\n", new[] { greeting }.Concat(lines).Concat(action is { } t ? [$"{t.Text}: {t.Url}"] : []))
                   + $"\n\n— {SiteName}";
        return new EmailContent(subject, html, text);
    }
}
