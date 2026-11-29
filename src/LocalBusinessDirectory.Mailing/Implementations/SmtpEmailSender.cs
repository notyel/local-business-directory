using LocalBusinessDirectory.Mailing.Abstractions;
using LocalBusinessDirectory.Mailing.Configuration;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LocalBusinessDirectory.Mailing.Implementations;

/// <summary>Envío SMTP con MailKit (derivado de <c>Nakanaba.Services.Mailing.EmailSender</c>).</summary>
public sealed class SmtpEmailSender(IOptions<SmtpSettings> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.Host);

    public async Task SendAsync(OutgoingEmail email, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!IsConfigured)
        {
            throw new InvalidOperationException("No hay servidor SMTP configurado (SmtpSettings:Host).");
        }

        var message = BuildMessage(settings, email);
        using var client = new SmtpClient { Timeout = Math.Max(5, settings.TimeoutSeconds) * 1000 };
        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, SocketOptions(settings), cancellationToken);
            if (!string.IsNullOrWhiteSpace(settings.User))
            {
                await client.AuthenticateAsync(settings.User, settings.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
            logger.LogInformation("Correo {MessageId} enviado a {Count} destinatario(s).", message.MessageId, email.To.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // El destinatario no se registra: es un dato personal y el outbox ya guarda el intento.
            logger.LogError(ex, "Error enviando el correo {MessageId} por SMTP ({Host}:{Port}).", message.MessageId, settings.Host, settings.Port);
            throw;
        }
    }

    /// <summary>Construye el mensaje MIME (HTML + texto alternativo + adjuntos).</summary>
    public static MimeMessage BuildMessage(SmtpSettings settings, OutgoingEmail email)
    {
        if (email.To.Count == 0)
        {
            throw new ArgumentException("El correo no tiene destinatarios.", nameof(email));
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
