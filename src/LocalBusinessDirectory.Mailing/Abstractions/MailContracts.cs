using System.Globalization;

namespace LocalBusinessDirectory.Mailing.Abstractions;

/// <summary>
/// Petición de correo: el tipo y los valores de sus marcadores. Los valores son texto plano; el renderizador los
/// codifica en HTML, de modo que un nombre como <c>&lt;script&gt;</c> nunca se interpreta.
/// </summary>
public sealed class MailRequest
{
    private readonly Dictionary<string, string?> _values = new(StringComparer.Ordinal);

    public MailRequest(MailType type)
    {
        Type = type;
    }

    public MailType Type { get; }

    public IReadOnlyDictionary<string, string?> Values => _values;

    public static MailRequest Create(MailType type) => new(type);

    /// <summary>Agrega o reemplaza un marcador. Un valor vacío oculta las secciones <c>{{#Nombre}}…{{/Nombre}}</c>.</summary>
    public MailRequest With(string name, string? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _values[name] = value;
        return this;
    }

    public MailRequest With(string name, int value) => With(name, value.ToString(CultureInfo.InvariantCulture));
}

/// <summary>Correo listo para enviar o guardar en el outbox.</summary>
public sealed record RenderedMail(string Subject, string HtmlBody, string TextBody);

/// <summary>Registro de tipos de correo. Todos los asuntos viven aquí y no repartidos por los servicios de dominio.</summary>
public interface IMailFactory
{
    MailConfig GetConfig(MailType mailType);

    /// <summary>Igual que <see cref="GetConfig"/> pero sin lanzar cuando el tipo no está registrado.</summary>
    bool TryGetConfig(MailType mailType, out MailConfig? config);
}

/// <summary>Arma el correo completo (diseño común + cuerpo) y reemplaza los marcadores.</summary>
public interface ITemplateRenderer
{
    RenderedMail Render(MailRequest request);
}

public sealed class EmailAttachment
{
    public required string FileName { get; init; }
    public required byte[] Content { get; init; }
    public string ContentType { get; init; } = "application/pdf";
}

/// <summary>Mensaje de salida ya renderizado.</summary>
public sealed record OutgoingEmail(
    IReadOnlyList<string> To,
    string Subject,
    string HtmlBody,
    string? TextBody = null,
    string? MessageId = null,
    IReadOnlyList<EmailAttachment>? Attachments = null);

/// <summary>Envío por SMTP.</summary>
public interface IEmailSender
{
    /// <summary>Indica si hay un servidor SMTP configurado.</summary>
    bool IsConfigured { get; }

    Task SendAsync(OutgoingEmail email, CancellationToken cancellationToken = default);
}
