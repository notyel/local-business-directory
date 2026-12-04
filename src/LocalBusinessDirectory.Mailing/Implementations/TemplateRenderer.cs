using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using LocalBusinessDirectory.Mailing.Abstractions;
using LocalBusinessDirectory.Mailing.Configuration;
using LocalBusinessDirectory.Mailing.Resources;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Mailing.Implementations;

/// <summary>
/// Renderiza los correos a partir de las plantillas incrustadas: <c>Common/BaseEmail.html</c> envuelve la cabecera,
/// el cuerpo del tipo de correo y el pie. Marcadores:
/// <list type="bullet">
/// <item><c>{{Nombre}}</c>: valor de la petición o de la marca, siempre codificado en HTML.</item>
/// <item><c>{{#Nombre}}…{{/Nombre}}</c>: sección que solo se muestra si el valor no está vacío.</item>
/// </list>
/// Es Singleton y seguro entre hilos: las plantillas se leen una sola vez y quedan en memoria.
/// </summary>
/// <param name="factory">Dependencia <see cref="IMailFactory"/>.</param>
/// <param name="settings">Configuración.</param>
/// <param name="timeProvider">Reloj.</param>
public sealed partial class TemplateRenderer(IMailFactory factory, IOptions<MailingSettings> settings, TimeProvider timeProvider) : ITemplateRenderer
{
    private const string ResourcePrefix = "Mailing.Templates.";

    // Codifica los caracteres especiales de HTML pero deja legibles tildes, eñes y símbolos (★).
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All);
    private static readonly Assembly ResourceAssembly = typeof(TemplateRenderer).Assembly;
    private static readonly Lazy<IReadOnlyDictionary<string, string>> ResourceNames = new(LoadResourceNames);

    private readonly ConcurrentDictionary<string, string> _templates = new(StringComparer.OrdinalIgnoreCase);
    private readonly IMailFactory _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    private readonly MailingSettings _settings = (settings ?? throw new ArgumentNullException(nameof(settings))).Value;

    /// <inheritdoc />
    public RenderedMail Render(MailRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var config = _factory.GetConfig(request.Type);
        var values = BuildValues(request, config.Tone);

        var subject = ReplaceText(config.Subject, values);
        values["Subject"] = subject;
        values["Preheader"] = ReplaceText(config.Preheader, values);

        var body = ReplaceHtml(LoadTemplate(config.TemplateName), values);
        var layout = LoadTemplate("Common/BaseEmail.html")
            .Replace("{{Header}}", LoadTemplate("Common/Header.html"), StringComparison.Ordinal)
            .Replace("{{Footer}}", LoadTemplate("Common/Footer.html"), StringComparison.Ordinal);

        // El cuerpo ya está renderizado (y codificado): se inserta después de reemplazar el diseño para que un valor
        // que contenga "{{Algo}}" no se vuelva a interpretar.
        const string bodySlot = "\u0000BODY\u0000";
        var html = ReplaceHtml(layout.Replace("{{Body}}", bodySlot, StringComparison.Ordinal), values)
            .Replace(bodySlot, body, StringComparison.Ordinal);

        var text = ToPlainText(body)
                   + $"\n\n—\n{_settings.SiteName} · {_settings.Tagline}\n{_settings.SiteUrl.TrimEnd('/')}";
        return new RenderedMail(subject, html, text);
    }

    private Dictionary<string, string?> BuildValues(MailRequest request, MailTone tone)
    {
        var siteUrl = _settings.SiteUrl.TrimEnd('/');
        var (toneColor, toneSoft, toneLabel) = tone switch
        {
            MailTone.Success => ("#12804F", "#ECF8F1", "✓"),
            MailTone.Warning => ("#8A6A00", "#FFF9E5", "!"),
            MailTone.Alert => ("#E92D35", "#FDECEC", "!"),
            _ => ("#FFC400", "#FFF9E5", "★")
        };

        var values = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["SiteName"] = _settings.SiteName,
            ["SiteUrl"] = siteUrl,
            ["Tagline"] = _settings.Tagline,
            ["ContactEmail"] = _settings.ContactEmail,
            ["PrivacyUrl"] = siteUrl + _settings.PrivacyPath,
            ["MadeBy"] = _settings.MadeBy,
            ["MadeByUrl"] = _settings.MadeByUrl,
            ["Year"] = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(_settings.TimeZoneId)).Year.ToString(CultureInfo.InvariantCulture),
            ["ToneColor"] = toneColor,
            ["ToneSoft"] = toneSoft,
            ["ToneIcon"] = toneLabel
        };

        foreach (var (key, value) in request.Values)
        {
            values[key] = value;
        }

        return values;
    }

    private string LoadTemplate(string name) => _templates.GetOrAdd(name.Replace('\\', '/'), static key =>
    {
        if (!ResourceNames.Value.TryGetValue(key, out var resource))
        {
            throw new FileNotFoundException(ErrorMessages.Format(ErrorMessages.NoExisteLaPlantillaDeCorreo, key), key);
        }

        using var stream = ResourceAssembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    });

    /// <summary>Nombres de recurso normalizados ("Identity/VerifyEmail.html" → nombre real del manifiesto).</summary>
    private static IReadOnlyDictionary<string, string> LoadResourceNames() =>
        ResourceAssembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .ToDictionary(n => n[ResourcePrefix.Length..].Replace('\\', '/'), n => n, StringComparer.OrdinalIgnoreCase);

    internal static bool TemplateExists(string name) => ResourceNames.Value.ContainsKey(name.Replace('\\', '/'));

    private static string ReplaceHtml(string template, IReadOnlyDictionary<string, string?> values)
    {
        var withSections = SectionRegex().Replace(template, m =>
            string.IsNullOrWhiteSpace(values.GetValueOrDefault(m.Groups["name"].Value)) ? string.Empty : m.Groups["content"].Value);
        return PlaceholderRegex().Replace(withSections, m => Html.Encode(values.GetValueOrDefault(m.Groups["name"].Value) ?? string.Empty));
    }

    private static string ReplaceText(string template, IReadOnlyDictionary<string, string?> values) =>
        PlaceholderRegex().Replace(template, m => values.GetValueOrDefault(m.Groups["name"].Value) ?? string.Empty);

    /// <summary>Versión en texto plano del cuerpo: enlaces como "texto: url", párrafos separados por línea en blanco.</summary>
    internal static string ToPlainText(string html)
    {
        var text = HiddenRegex().Replace(html, string.Empty);
        text = LinkRegex().Replace(text, m =>
        {
            var url = WebUtility.HtmlDecode(m.Groups["href"].Value);
            var label = WebUtility.HtmlDecode(TagRegex().Replace(m.Groups["label"].Value, string.Empty)).Trim();
            return label.Length == 0 || label == url || url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ? (label.Length == 0 ? url : label) : $"{label}: {url}";
        });
        text = LineBreakRegex().Replace(text, "\n");
        text = BlockEndRegex().Replace(text, "\n\n");
        text = ListItemRegex().Replace(text, "\n• ");
        text = WebUtility.HtmlDecode(TagRegex().Replace(text, string.Empty));
        var lines = text.Split('\n').Select(l => WhitespaceRegex().Replace(l, " ").Trim());
        return BlankLinesRegex().Replace(string.Join('\n', lines), "\n\n").Trim();
    }

    [GeneratedRegex(@"\{\{#(?<name>[A-Za-z][A-Za-z0-9]*)\}\}(?<content>.*?)\{\{/\k<name>\}\}", RegexOptions.Singleline)]
    private static partial Regex SectionRegex();

    [GeneratedRegex(@"\{\{(?<name>[A-Za-z][A-Za-z0-9]*)\}\}")]
    private static partial Regex PlaceholderRegex();

    [GeneratedRegex("<(?:style|head|title)[^>]*>.*?</(?:style|head|title)>|<[^>]+data-hidden[^>]*>.*?</[a-z]+>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex HiddenRegex();

    [GeneratedRegex("<a\\b[^>]*href=\"(?<href>[^\"]*)\"[^>]*>(?<label>.*?)</a>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakRegex();

    [GeneratedRegex(@"</(?:p|h1|h2|h3|tr|table|div|ul|ol)>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockEndRegex();

    [GeneratedRegex(@"<li\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ListItemRegex();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"[ \t\r\f\v]+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLinesRegex();
}
