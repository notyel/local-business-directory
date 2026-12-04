using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using LocalBusinessDirectory.Application.Content;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Content;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using YamlDotNet.Serialization;

namespace LocalBusinessDirectory.Infrastructure.Blog;

/// <summary>El archivo no cumple el formato del blog; el mensaje explica qué corregir.</summary>
public sealed class BlogContentException(string message) : Exception(message);

public sealed record ParsedBlogPost(
    string Slug,
    DateOnly PublishedOn,
    string Title,
    string Description,
    DateOnly? UpdatedOn,
    string? UpdateNote,
    string? Category,
    IReadOnlyList<string> Tags,
    string? Author,
    string? HeroImage,
    string? ThumbnailImage,
    string? ImageAlt,
    bool HideCta,
    string Markdown,
    string Html,
    string PlainText,
    IReadOnlyList<BlogHeading> Toc,
    int WordCount,
    int ReadingMinutes,
    bool HasCode);

public sealed record ParsedBlogAuthor(string Slug, string Name, string JobTitle, string Bio, string? Image, IReadOnlyList<BlogAuthorLink> Links);

/// <summary>
/// Convierte un archivo del blog (front matter YAML + Markdown) en los datos que se guardan en la base: HTML, texto plano
/// para la búsqueda, índice de títulos, conteo de palabras y marcadores <c>{{clave}}</c> ya reemplazados.
/// Mismo formato que el motor de nakanaba-web: <c>posts/{año}/MM-DD-slug.md</c>.
/// </summary>
public sealed partial class BlogMarkdownProcessor
{
    /// <summary>Súbelo cuando cambie el renderizado: fuerza a reindexar todos los artículos en el siguiente arranque.</summary>
    public const string RendererVersion = "2";

    private const int WordsPerMinute = 200;

    private readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Use<ImageBlockExtension>()
        .Use<TableWidthExtension>()
        .Build();

    private readonly IDeserializer _yaml = new DeserializerBuilder().IgnoreUnmatchedProperties().Build();

    public ParsedBlogPost ParsePost(string relativePath, string content, IReadOnlyDictionary<string, string> tokens, IReadOnlyList<BlogPlaceRef>? places = null)
    {
        var (meta, body) = SplitFrontMatter(content);
        var (fileDate, slug) = ParseFileName(relativePath);

        string? Get(string key) => meta.TryGetValue(key, out var value) && value is string s && !string.IsNullOrWhiteSpace(s)
            ? ReplaceTokens(s.Trim(), tokens)
            : null;

        var title = Get("title") ?? throw new BlogContentException("Falta el título (title) en el front matter.");
        var description = Get("description") ?? throw new BlogContentException("Falta la descripción (description) en el front matter.");
        if (title.Length > BlogPost.MaxTitleLength)
        {
            throw new BlogContentException($"El título supera {BlogPost.MaxTitleLength} caracteres.");
        }

        if (description.Length > BlogPost.MaxDescriptionLength)
        {
            throw new BlogContentException($"La descripción supera {BlogPost.MaxDescriptionLength} caracteres.");
        }

        var date = Get("date") is { } rawDate
            ? ParseDate(rawDate) ?? throw new BlogContentException($"La fecha '{rawDate}' no es válida (use AAAA-MM-DD).")
            : fileDate ?? throw new BlogContentException("Falta la fecha (date) y el nombre del archivo no la trae (MM-DD-slug.md).");

        var markdown = ReplaceTokens(body, tokens).Trim();
        var document = Markdig.Markdown.Parse(markdown, _pipeline);
        if (Get("municipio") is { } municipality && places is not null)
        {
            new BlogPlaceLinks(places.Where(p => p.MunicipalityCode == municipality)).Apply(document);
        }

        var html = Markdig.Markdown.ToHtml(document, _pipeline)
            // Las casillas de las listas de tareas no tienen etiqueta: el texto de la tarea está al lado.
            .Replace("<input disabled=\"disabled\" type=\"checkbox\"", "<input disabled=\"disabled\" type=\"checkbox\" aria-hidden=\"true\" tabindex=\"-1\"", StringComparison.Ordinal);
        var plainText = WebUtility.HtmlDecode(Markdig.Markdown.ToPlainText(markdown, _pipeline)).Trim();
        var words = WordPattern().Count(plainText);

        return new ParsedBlogPost(
            slug,
            date,
            title,
            description,
            Get("updated") is { } updated ? ParseDate(updated) ?? throw new BlogContentException($"La fecha de actualización '{updated}' no es válida.") : null,
            Get("updateNote"),
            Get("category"),
            ReadList(meta, "tags", tokens),
            Get("author"),
            Get("heroImage"),
            Get("thumbnailImage") ?? Get("heroImage"),
            Get("imageAlt") ?? title,
            bool.TryParse(Get("hideCta"), out var hideCta) && hideCta,
            markdown,
            html,
            plainText,
            ExtractToc(document),
            words,
            Math.Max(1, (int)Math.Ceiling(words / (double)WordsPerMinute)),
            html.Contains("<pre><code", StringComparison.Ordinal));
    }

    public ParsedBlogAuthor ParseAuthor(string relativePath, string content)
    {
        var (meta, body) = SplitFrontMatter(content);
        var slug = Path.GetFileNameWithoutExtension(relativePath).ToLowerInvariant();
        if (TextUtils.Slugify(slug, 100) != slug)
        {
            throw new BlogContentException($"El nombre del archivo '{slug}' no es un slug válido (minúsculas, números y guiones).");
        }

        string? Get(string key) => meta.TryGetValue(key, out var value) && value is string s && !string.IsNullOrWhiteSpace(s) ? s.Trim() : null;

        var links = new List<BlogAuthorLink>();
        if (meta.TryGetValue("links", out var rawLinks) && rawLinks is IEnumerable<object> items)
        {
            foreach (var item in items.OfType<IDictionary<object, object>>())
            {
                var label = item.TryGetValue("label", out var l) ? l?.ToString() : null;
                var url = item.TryGetValue("url", out var u) ? u?.ToString() : null;
                if (!string.IsNullOrWhiteSpace(label) && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
                {
                    links.Add(new BlogAuthorLink(label.Trim(), uri.ToString()));
                }
            }
        }

        return new ParsedBlogAuthor(
            slug,
            Get("name") ?? throw new BlogContentException("Falta el nombre (name) del autor."),
            Get("jobTitle") ?? string.Empty,
            WebUtility.HtmlDecode(Markdig.Markdown.ToPlainText(body.Trim(), _pipeline)).Trim(),
            Get("image"),
            links);
    }

    /// <summary><c>posts/2026/08-29-que-es-un-catalogo.md</c> → (2026-08-29, "que-es-un-catalogo").</summary>
    public static (DateOnly? Date, string Slug) ParseFileName(string relativePath)
    {
        var name = Path.GetFileNameWithoutExtension(relativePath);
        var match = FileNamePattern().Match(name);
        if (!match.Success)
        {
            throw new BlogContentException($"El archivo '{name}' debe llamarse MM-DD-slug.md (por ejemplo 08-29-mi-articulo.md).");
        }

        var slug = match.Groups["slug"].Value;
        if (TextUtils.Slugify(slug, BlogPost.MaxSlugLength) != slug)
        {
            throw new BlogContentException($"El slug '{slug}' no es válido: use minúsculas sin tildes, números y guiones.");
        }

        var folder = Path.GetFileName(Path.GetDirectoryName(relativePath) ?? string.Empty);
        DateOnly? date = int.TryParse(folder, NumberStyles.None, CultureInfo.InvariantCulture, out var year) && year is >= 2000 and <= 2100 &&
                         DateOnly.TryParseExact($"{year:D4}-{match.Groups["month"].Value}-{match.Groups["day"].Value}", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
        return (date, slug);
    }

    /// <summary>Claves de los marcadores <c>{{clave}}</c> del texto, sin repetir y en orden (minúsculas).</summary>
    public static IEnumerable<string> UsedTokens(string text) =>
        TokenPattern().Matches(text).Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().Order(StringComparer.Ordinal);

    /// <summary>Código DANE del municipio del artículo (<c>municipio: "13001"</c>) sin analizar todo el archivo.</summary>
    public static string? MunicipalityOf(string content) => MunicipalityPattern().Match(content) is { Success: true } match ? match.Groups[1].Value : null;

    /// <summary>Los marcadores desconocidos se dejan tal cual para que se noten al revisar el artículo.</summary>
    public static string ReplaceTokens(string text, IReadOnlyDictionary<string, string> tokens) =>
        tokens.Count == 0 || !text.Contains("{{", StringComparison.Ordinal)
            ? text
            : TokenPattern().Replace(text, m => tokens.TryGetValue(m.Groups[1].Value, out var value) ? value : m.Value);

    private (Dictionary<string, object?> Meta, string Body) SplitFrontMatter(string content)
    {
        content = content.TrimStart('﻿').Replace("\r\n", "\n", StringComparison.Ordinal);
        if (!content.StartsWith("---\n", StringComparison.Ordinal))
        {
            throw new BlogContentException("El archivo debe empezar con el front matter entre líneas '---'.");
        }

        var end = content.IndexOf("\n---", 3, StringComparison.Ordinal);
        if (end < 0)
        {
            throw new BlogContentException("El front matter no se cierra con una línea '---'.");
        }

        var yaml = content[4..end];
        var bodyStart = content.IndexOf('\n', end + 1);
        var body = bodyStart < 0 ? string.Empty : content[(bodyStart + 1)..];
        try
        {
            var meta = _yaml.Deserialize<Dictionary<string, object?>>(yaml) ?? [];
            return (new Dictionary<string, object?>(meta, StringComparer.OrdinalIgnoreCase), body);
        }
        catch (YamlDotNet.Core.YamlException ex)
        {
            throw new BlogContentException($"El front matter no es YAML válido (línea {ex.Start.Line}): {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    /// <summary>Lista como texto separado por comas (<c>tags: "a, b"</c>) o como lista YAML.</summary>
    private static IReadOnlyList<string> ReadList(Dictionary<string, object?> meta, string key, IReadOnlyDictionary<string, string> tokens)
    {
        if (!meta.TryGetValue(key, out var value) || value is null)
        {
            return [];
        }

        var raw = value is string s ? s.Split(',') : value is IEnumerable<object> list ? list.Select(o => o?.ToString() ?? string.Empty) : [];
        return raw.Select(t => ReplaceTokens(t.Trim(), tokens)).Where(t => t.Length > 0)
            .DistinctBy(t => TextUtils.Slugify(t, 100)).ToList();
    }

    private static DateOnly? ParseDate(string value) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? DateOnly.FromDateTime(date) : null;

    private static List<BlogHeading> ExtractToc(MarkdownDocument document) =>
        document.Descendants<HeadingBlock>()
            .Where(h => h.Level is 2 or 3 && h.GetAttributes().Id is { Length: > 0 })
            .Select(h => new BlogHeading(h.GetAttributes().Id!, InlineText(h.Inline), h.Level))
            .Where(h => h.Text.Length > 0)
            .ToList();

    internal static string InlineText(ContainerInline? inline) =>
        inline is null
            ? string.Empty
            : string.Concat(inline.Descendants().Select(i => i switch
            {
                LiteralInline literal => literal.Content.ToString(),
                CodeInline code => code.Content,
                _ => string.Empty
            })).Trim();

    [GeneratedRegex(@"\{\{\s*([\w.\-]+)\s*\}\}")]
    private static partial Regex TokenPattern();

    [GeneratedRegex(@"^municipio:\s*[""']?(\d{5})\b", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex MunicipalityPattern();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordPattern();

    [GeneratedRegex(@"^(?<month>\d{2})-(?<day>\d{2})-(?<slug>.+)$")]
    private static partial Regex FileNamePattern();
}
