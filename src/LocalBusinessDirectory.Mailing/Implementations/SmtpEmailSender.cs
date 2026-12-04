using LocalBusinessDirectory.Mailing.Abstractions;
using LocalBusinessDirectory.Mailing.Configuration;
using LocalBusinessDirectory.Mailing.Resources;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LocalBusinessDirectory.Mailing.Implementations;

/// <summary>Envío SMTP con MailKit (derivado de <c>Nakanaba.Services.Mailing.EmailSender</c>).</summary>
/// <param name="options">Opciones.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class SmtpEmailSender(IOptions<SmtpSettings> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly IOptions<SmtpSettings> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly ILogger<SmtpEmailSender> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.Value.Host);

    /// <inheritdoc />
    public async Task SendAsync(OutgoingEmail email, CancellationToken cancellationToken = default)
    {
        var settings = _options.Value;
        if (!IsConfigured)
        {
            throw new InvalidOperationException(ErrorMessages.NoHayServidorSMTPConfiguradoSmtpSettingsHost);
        }

        var message = BuildMessage(settings, email);
        using var client = new SmtpClient { Timeout = Math.Max(5, settings.TimeoutSeconds) * 1000 };
        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, SocketOptions(settings), cancellationToken).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(settings.User))
            {
                await client.AuthenticateAsync(settings.User, settings.Password, cancellationToken).ConfigureAwait(false);
            }

            await client.SendAsync(message, cancellationToken).ConfigureAwait(false);
            await client.DisconnectAsync(true, cancellationToken).ConfigureAwait(false);
            _logger.LogInformation(LogMessages.CorreoEnviadoADestinatarioS, message.MessageId, email.To.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // El destinatario no se registra: es un dato personal y el outbox ya guarda el intento.
            _logger.LogError(ex, LogMessages.ErrorEnviandoElCorreoPorSMTP, message.MessageId, settings.Host, settings.Port);
            throw;
        }
    }

    /// <summary>Construye el mensaje MIME (HTML + texto alternativo + adjuntos).</summary>
    /// <param name="settings">Configuración.</param>
    /// <param name="email">Correo electrónico.</param>
    /// <returns>Los datos solicitados (<see cref="MimeMessage"/>).</returns>
    public static MimeMessage BuildMessage(SmtpSettings settings, OutgoingEmail email)
    {
        if (email.To.Count == 0)
        {
            throw new ArgumentException(ErrorMessages.ElCorreoNoTieneDestinatarios, nameof(email));
        }

        var fromAddress = string.IsNullOrWhiteSpace(settings.FromEmail) ? settings.User : settings.FromEmail;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.FromName, fromAddress));
        if (!string.IsNullOrWhiteSpace(settings.User) && !string.Equals(settings.User, fromAddress, StringComparison.OrdinalIgnoreCase))
        {
            // Igual que en Nakanaba: la cuenta autenticada figura como remitente técnico.
            message.Sender = new MailboxAddress(settings.FromName, settings.User);
        }

        message.To.AddRange(email.To.Select(MailboxAddress.Parse));
        message.Subject = email.Subject;
        message.MessageId = email.MessageId ?? MimeKit.Utils.MimeUtils.GenerateMessageId(fromAddress.Split('@').Last());

        var builder = new BodyBuilder { HtmlBody = email.HtmlBody, TextBody = email.TextBody };
        MailAssets.AddReferenced(builder, email.HtmlBody);
        foreach (var attachment in email.Attachments ?? [])
        {
            builder.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
        }

        message.Body = builder.ToMessageBody();
        return message;
    }

    private static SecureSocketOptions SocketOptions(SmtpSettings settings) => settings.EnableSsl
        ? settings.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls
        : SecureSocketOptions.StartTlsWhenAvailable;
}
