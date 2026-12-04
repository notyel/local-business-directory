using System.Globalization;
using System.Net.Mail;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Mailing.Abstractions;

namespace LocalBusinessDirectory.Application.Notifications;

/// <summary>Persistencia de la bandeja de salida.</summary>
public interface IEmailRepository : IRepository<EmailMessage>
{
    /// <summary>
    /// Reserva hasta <paramref name="take"/> correos vencidos para esta instancia. Las filas quedan bloqueadas
    /// (<c>FOR UPDATE SKIP LOCKED</c>) hasta que termine la transacción actual, de modo que dos despachadores
    /// concurrentes nunca toman el mismo correo.
    /// </summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="take">Máximo de elementos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<EmailMessage>> ClaimDueAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default);
}

/// <summary>Encola correos en el outbox; se confirman con la unidad de trabajo del caso de uso.</summary>
public interface IEmailQueue
{
    /// <summary>Agrega un correo a la bandeja de salida.</summary>
    /// <param name="toAddress">Correo del destinatario.</param>
    /// <param name="request">Solicitud.</param>
    void Enqueue(string toAddress, MailRequest request);
}

/// <summary>Renderiza el correo con la librería de correo (LocalBusinessDirectory.Mailing) y lo guarda en el outbox.</summary>
/// <param name="repository">Dependencia <see cref="IEmailRepository"/>.</param>
/// <param name="renderer">Dependencia <see cref="ITemplateRenderer"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class EmailQueue(IEmailRepository repository, ITemplateRenderer renderer, IClock clock) : IEmailQueue
{
    private readonly IEmailRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly ITemplateRenderer _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public void Enqueue(string toAddress, MailRequest request)
    {
        if (!IsValidAddress(toAddress))
        {
            throw new ArgumentException(ErrorMessages.DireccionDeCorreoInvalida, nameof(toAddress));
        }

        var mail = _renderer.Render(request);
        var now = _clock.UtcNow;
        _repository.Add(new EmailMessage
        {
            ToAddress = toAddress.Trim(),
            Subject = mail.Subject,
            HtmlBody = mail.HtmlBody,
            TextBody = mail.TextBody,
            CreatedAt = now,
            NextAttemptAt = now
        });
    }

    /// <summary>Indica si la dirección de correo es válida.</summary>
    /// <param name="address">Dirección de correo.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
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
    /// <summary>Entrega un correo.</summary>
    /// <param name="message">Mensaje.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

/// <summary>
/// Catálogo de correos de Nayuba: arma cada <see cref="MailRequest"/> con los datos del caso de uso. Asuntos, textos y
/// diseño viven en la librería de correo (<c>MailFactory</c> y <c>Templates/</c>).
/// </summary>
public static class EmailTemplates
{
    /// <summary>Nombre del sitio.</summary>
    public const string SiteName = "Nayuba";

    /// <summary>Correo para verificar la cuenta.</summary>
    /// <param name="displayName">Nombre para mostrar.</param>
    /// <param name="link">Enlace.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest VerifyEmail(string displayName, string link) =>
        MailRequest.Create(MailType.VerifyEmail).With("Name", displayName).With("ActionUrl", link);

    /// <summary>Correo para restablecer la contraseña.</summary>
    /// <param name="displayName">Nombre para mostrar.</param>
    /// <param name="link">Enlace.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest PasswordReset(string displayName, string link) =>
        MailRequest.Create(MailType.PasswordReset).With("Name", displayName).With("ActionUrl", link);

    /// <summary>Correo de contraseña cambiada.</summary>
    /// <param name="displayName">Nombre para mostrar.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest PasswordChanged(string displayName) =>
        MailRequest.Create(MailType.PasswordChanged).With("Name", displayName);

    /// <summary>Correo de reseña nueva.</summary>
    /// <param name="ownerName">Nombre del propietario.</param>
    /// <param name="businessName">Nombre del negocio.</param>
    /// <param name="rating">Calificación.</param>
    /// <param name="link">Enlace.</param>
    /// <param name="photoCount">Cantidad de fotos.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest NewReview(string ownerName, string businessName, int rating, string link, int photoCount = 0) =>
        MailRequest.Create(MailType.NewReview)
            .With("Name", ownerName)
            .With("BusinessName", businessName)
            .With("Rating", rating)
            .With("Stars", new string('★', Math.Clamp(rating, 0, 5)) + new string('☆', 5 - Math.Clamp(rating, 0, 5)))
            .With("PhotoCount", photoCount > 0 ? photoCount.ToString(CultureInfo.InvariantCulture) : null)
            .With("ActionUrl", link);

    /// <summary>Correo de negocio suspendido.</summary>
    /// <param name="ownerName">Nombre del propietario.</param>
    /// <param name="businessName">Nombre del negocio.</param>
    /// <param name="reason">Motivo.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest BusinessSuspended(string ownerName, string businessName, string? reason) =>
        MailRequest.Create(MailType.BusinessSuspended)
            .With("Name", ownerName)
            .With("BusinessName", businessName)
            .With("Reason", string.IsNullOrWhiteSpace(reason) ? "No se indicó un motivo." : reason);

    /// <summary>Correo de negocio aprobado.</summary>
    /// <param name="ownerName">Nombre del propietario.</param>
    /// <param name="businessName">Nombre del negocio.</param>
    /// <param name="link">Enlace.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest BusinessApproved(string ownerName, string businessName, string link) =>
        MailRequest.Create(MailType.BusinessApproved).With("Name", ownerName).With("BusinessName", businessName).With("ActionUrl", link);

    /// <summary>Correo de reclamación resuelta.</summary>
    /// <param name="name">Nombre.</param>
    /// <param name="businessName">Nombre del negocio.</param>
    /// <param name="approved">Si fue aprobada.</param>
    /// <param name="note">Nota.</param>
    /// <param name="link">Enlace.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest ClaimResolved(string name, string businessName, bool approved, string? note, string link) =>
        MailRequest.Create(approved ? MailType.ClaimApproved : MailType.ClaimRejected)
            .With("Name", name)
            .With("BusinessName", businessName)
            .With("Note", note)
            .With("ActionUrl", link);

    /// <summary>Correo de propiedad transferida.</summary>
    /// <param name="name">Nombre.</param>
    /// <param name="businessName">Nombre del negocio.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest OwnershipTransferred(string name, string businessName) =>
        MailRequest.Create(MailType.OwnershipTransferred).With("Name", name).With("BusinessName", businessName);

    /// <summary>Correo de orden creada.</summary>
    /// <param name="name">Nombre.</param>
    /// <param name="orderNumber">Número de la orden.</param>
    /// <param name="description">Descripción.</param>
    /// <param name="amountCop">Valor en pesos colombianos.</param>
    /// <param name="paymentInstructions">Instrucciones de pago.</param>
    /// <param name="link">Enlace.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest OrderCreated(string name, string orderNumber, string description, long amountCop, string paymentInstructions, string link) =>
        MailRequest.Create(MailType.OrderCreated)
            .With("Name", name)
            .With("OrderNumber", orderNumber)
            .With("Description", description)
            .With("Amount", FormatCop(amountCop))
            .With("PaymentInstructions", paymentInstructions)
            .With("ActionUrl", link);

    /// <summary>Correo de orden pagada.</summary>
    /// <param name="name">Nombre.</param>
    /// <param name="orderNumber">Número de la orden.</param>
    /// <param name="description">Descripción.</param>
    /// <param name="link">Enlace.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest OrderPaid(string name, string orderNumber, string description, string link) =>
        MailRequest.Create(MailType.OrderPaid)
            .With("Name", name)
            .With("OrderNumber", orderNumber)
            .With("Description", description)
            .With("ActionUrl", link);

    /// <summary>Correo de suscripción por vencer.</summary>
    /// <param name="name">Nombre.</param>
    /// <param name="businessName">Nombre del negocio.</param>
    /// <param name="planName">Nombre del plan.</param>
    /// <param name="endsAtLocal">Vencimiento en hora local.</param>
    /// <param name="link">Enlace.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest SubscriptionExpiring(string name, string businessName, string planName, DateTime endsAtLocal, string link) =>
        MailRequest.Create(MailType.SubscriptionExpiring)
            .With("Name", name)
            .With("BusinessName", businessName)
            .With("PlanName", planName)
            .With("EndsAt", endsAtLocal.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture))
            .With("ActionUrl", link);

    /// <summary>Da formato a un valor en pesos colombianos.</summary>
    /// <param name="amount">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string FormatCop(long amount) =>
        "$ " + amount.ToString("N0", CultureInfo.GetCultureInfo("es-CO")) + " COP";
}
