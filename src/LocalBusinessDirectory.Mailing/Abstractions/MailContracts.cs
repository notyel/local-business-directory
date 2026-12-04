using System.Globalization;

namespace LocalBusinessDirectory.Mailing.Abstractions;

/// <summary>
/// Petición de correo: el tipo y los valores de sus marcadores. Los valores son texto plano; el renderizador los
/// codifica en HTML, de modo que un nombre como <c>&lt;script&gt;</c> nunca se interpreta.
/// </summary>
public sealed class MailRequest
{
    private readonly Dictionary<string, string?> _values = new(StringComparer.Ordinal);

    /// <summary>Crea una instancia de <see cref="MailRequest"/>.</summary>
    /// <param name="type">Tipo.</param>
    public MailRequest(MailType type)
    {
        Type = type;
    }

    /// <summary>Tipo.</summary>
    public MailType Type { get; }

    /// <summary>Valores.</summary>
    public IReadOnlyDictionary<string, string?> Values => _values;

    /// <summary>Crea una solicitud de correo.</summary>
    /// <param name="type">Tipo.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public static MailRequest Create(MailType type) => new(type);

    /// <summary>Agrega o reemplaza un marcador. Un valor vacío oculta las secciones <c>{{#Nombre}}…{{/Nombre}}</c>.</summary>
    /// <param name="name">Nombre.</param>
    /// <param name="value">Valor.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public MailRequest With(string name, string? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _values[name] = value;
        return this;
    }

    /// <summary>Agrega un valor a la plantilla.</summary>
    /// <param name="name">Nombre.</param>
    /// <param name="value">Valor.</param>
    /// <returns>Los datos solicitados (<see cref="MailRequest"/>).</returns>
    public MailRequest With(string name, int value) => With(name, value.ToString(CultureInfo.InvariantCulture));
}

/// <summary>Correo listo para enviar o guardar en el outbox.</summary>
/// <param name="Subject">Asunto.</param>
/// <param name="HtmlBody">Cuerpo en HTML.</param>
/// <param name="TextBody">Cuerpo en texto plano.</param>
public sealed record RenderedMail(string Subject, string HtmlBody, string TextBody);

/// <summary>Registro de tipos de correo. Todos los asuntos viven aquí y no repartidos por los servicios de dominio.</summary>
public interface IMailFactory
{
    /// <summary>Configuración de un tipo de correo.</summary>
    /// <param name="mailType">Tipo de correo.</param>
    /// <returns>Los datos solicitados (<see cref="MailConfig"/>).</returns>
    MailConfig GetConfig(MailType mailType);

    /// <summary>Igual que <see cref="GetConfig"/> pero sin lanzar cuando el tipo no está registrado.</summary>
    /// <param name="mailType">Tipo de correo.</param>
    /// <param name="config">Configuración.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    bool TryGetConfig(MailType mailType, out MailConfig? config);
}

/// <summary>Arma el correo completo (diseño común + cuerpo) y reemplaza los marcadores.</summary>
public interface ITemplateRenderer
{
    /// <summary>Construye un correo a partir de su plantilla.</summary>
    /// <param name="request">Solicitud.</param>
    /// <returns>Los datos solicitados (<see cref="RenderedMail"/>).</returns>
    RenderedMail Render(MailRequest request);
}

/// <summary>Archivo adjunto de un correo.</summary>
public sealed class EmailAttachment
{
    /// <summary>Nombre del archivo.</summary>
    public required string FileName { get; init; }

    /// <summary>Contenido.</summary>
    public required byte[] Content { get; init; }

    /// <summary>Tipo de contenido.</summary>
    public string ContentType { get; init; } = "application/pdf";
}

/// <summary>Mensaje de salida ya renderizado.</summary>
/// <param name="To">Destinatarios.</param>
/// <param name="Subject">Asunto.</param>
/// <param name="HtmlBody">Cuerpo en HTML.</param>
/// <param name="TextBody">Cuerpo en texto plano.</param>
/// <param name="MessageId">Identificador del mensaje.</param>
/// <param name="Attachments">Archivos adjuntos.</param>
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

    /// <summary>Envía un correo.</summary>
    /// <param name="email">Correo electrónico.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task SendAsync(OutgoingEmail email, CancellationToken cancellationToken = default);
}
