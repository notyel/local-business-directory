using System.Globalization;
using System.Net.Mail;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Mailing.Abstractions;

namespace LocalBusinessDirectory.Application.Notifications;

public interface IEmailRepository : IRepository<EmailMessage>
{
    /// <summary>
    /// Reserva hasta <paramref name="take"/> correos vencidos para esta instancia. Las filas quedan bloqueadas
    /// (<c>FOR UPDATE SKIP LOCKED</c>) hasta que termine la transacción actual, de modo que dos despachadores
    /// concurrentes nunca toman el mismo correo.
    /// </summary>
    Task<IReadOnlyList<EmailMessage>> ClaimDueAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default);
}

/// <summary>Encola correos en el outbox; se confirman con la unidad de trabajo del caso de uso.</summary>
public interface IEmailQueue
{
    void Enqueue(string toAddress, MailRequest request);
}

/// <summary>Renderiza el correo con la librería de correo (LocalBusinessDirectory.Mailing) y lo guarda en el outbox.</summary>
public sealed class EmailQueue(IEmailRepository repository, ITemplateRenderer renderer, IClock clock) : IEmailQueue
{
    public void Enqueue(string toAddress, MailRequest request)
    {
        if (!IsValidAddress(toAddress))
        {
            throw new ArgumentException("Dirección de correo inválida.", nameof(toAddress));
        }

        var mail = renderer.Render(request);
        var now = clock.UtcNow;
        repository.Add(new EmailMessage
        {
            ToAddress = toAddress.Trim(),
            Subject = mail.Subject,
            HtmlBody = mail.HtmlBody,
            TextBody = mail.TextBody,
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

/// <summary>
/// Catálogo de correos de Nayuba: arma cada <see cref="MailRequest"/> con los datos del caso de uso. Asuntos, textos y
/// diseño viven en la librería de correo (<c>MailFactory</c> y <c>Templates/</c>).
/// </summary>
public static class EmailTemplates
{
    public const string SiteName = "Nayuba";

    public static MailRequest VerifyEmail(string displayName, string link) =>
        MailRequest.Create(MailType.VerifyEmail).With("Name", displayName).With("ActionUrl", link);

    public static MailRequest PasswordReset(string displayName, string link) =>
        MailRequest.Create(MailType.PasswordReset).With("Name", displayName).With("ActionUrl", link);

    public static MailRequest PasswordChanged(string displayName) =>
        MailRequest.Create(MailType.PasswordChanged).With("Name", displayName);

    public static MailRequest NewReview(string ownerName, string businessName, int rating, string link, int photoCount = 0) =>
        MailRequest.Create(MailType.NewReview)
            .With("Name", ownerName)
            .With("BusinessName", businessName)
            .With("Rating", rating)
            .With("Stars", new string('★', Math.Clamp(rating, 0, 5)) + new string('☆', 5 - Math.Clamp(rating, 0, 5)))
            .With("PhotoCount", photoCount > 0 ? photoCount.ToString(CultureInfo.InvariantCulture) : null)
            .With("ActionUrl", link);

    public static MailRequest BusinessSuspended(string ownerName, string businessName, string? reason) =>
        MailRequest.Create(MailType.BusinessSuspended)
            .With("Name", ownerName)
            .With("BusinessName", businessName)
            .With("Reason", string.IsNullOrWhiteSpace(reason) ? "No se indicó un motivo." : reason);

    public static MailRequest BusinessApproved(string ownerName, string businessName, string link) =>
        MailRequest.Create(MailType.BusinessApproved).With("Name", ownerName).With("BusinessName", businessName).With("ActionUrl", link);

    public static MailRequest ClaimResolved(string name, string businessName, bool approved, string? note, string link) =>
        MailRequest.Create(approved ? MailType.ClaimApproved : MailType.ClaimRejected)
            .With("Name", name)
            .With("BusinessName", businessName)
            .With("Note", note)
            .With("ActionUrl", link);

    public static MailRequest OwnershipTransferred(string name, string businessName) =>
        MailRequest.Create(MailType.OwnershipTransferred).With("Name", name).With("BusinessName", businessName);

    public static MailRequest OrderCreated(string name, string orderNumber, string description, long amountCop, string paymentInstructions, string link) =>
        MailRequest.Create(MailType.OrderCreated)
            .With("Name", name)
            .With("OrderNumber", orderNumber)
            .With("Description", description)
            .With("Amount", FormatCop(amountCop))
            .With("PaymentInstructions", paymentInstructions)
            .With("ActionUrl", link);

    public static MailRequest OrderPaid(string name, string orderNumber, string description, string link) =>
        MailRequest.Create(MailType.OrderPaid)
            .With("Name", name)
            .With("OrderNumber", orderNumber)
            .With("Description", description)
            .With("ActionUrl", link);

    public static MailRequest SubscriptionExpiring(string name, string businessName, string planName, DateTime endsAtLocal, string link) =>
        MailRequest.Create(MailType.SubscriptionExpiring)
            .With("Name", name)
            .With("BusinessName", businessName)
            .With("PlanName", planName)
            .With("EndsAt", endsAtLocal.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture))
            .With("ActionUrl", link);

    public static string FormatCop(long amount) =>
        "$ " + amount.ToString("N0", CultureInfo.GetCultureInfo("es-CO")) + " COP";
}
