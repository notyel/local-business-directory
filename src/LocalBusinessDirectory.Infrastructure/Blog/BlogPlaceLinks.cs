using LocalBusinessDirectory.Domain.Common;
using Markdig.Extensions.CustomContainers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace LocalBusinessDirectory.Infrastructure.Blog;

/// <summary>Lugar de interés publicado en el directorio que un artículo puede enlazar.</summary>
/// <param name="Name">Nombre.</param>
/// <param name="Url">Dirección.</param>
/// <param name="MunicipalityCode">Código DIVIPOLA del municipio.</param>
public sealed record BlogPlaceRef(string Name, string Url, string MunicipalityCode);

/// <summary>
/// Enlaza un artículo con los lugares registrados de su municipio (<c>municipio: "13001"</c> en el front matter):
/// los títulos que son el nombre de un lugar, los bloques <c>:::lugar</c> y la primera mención de cada lugar en el texto.
/// La comparación ignora tildes y mayúsculas; un nombre que comparten dos lugares no se enlaza.
/// </summary>
internal sealed class BlogPlaceLinks
{
    /// <summary>Dato del contenedor <c>:::lugar</c> con su <see cref="BlogPlaceRef"/>, que usa el renderizador.</summary>
    public static readonly object PlaceKey = new();

    private const string NeighborhoodPrefix = "barrio ";

    private readonly List<(string Key, BlogPlaceRef Place)> _keys;
    private readonly Dictionary<string, BlogPlaceRef> _byKey;

    public BlogPlaceLinks(IEnumerable<BlogPlaceRef> places)
    {
        _byKey = places
            .SelectMany(p => Keys(p.Name).Select(key => (Key: key, Place: p)))
            .GroupBy(k => k.Key, StringComparer.Ordinal)
            .Where(g => g.Key.Length >= 4 && g.Select(k => k.Place.Url).Distinct().Count() == 1)
            .ToDictionary(g => g.Key, g => g.First().Place, StringComparer.Ordinal);
        // Los nombres largos primero: "Plaza de Santo Domingo" antes que un lugar llamado "Santo Domingo".
        _keys = _byKey.Select(k => (k.Key, k.Value)).OrderByDescending(k => k.Key.Length).ThenBy(k => k.Key, StringComparer.Ordinal).ToList();
    }

    public BlogPlaceRef? Find(string? name) => name is null ? null : _byKey.GetValueOrDefault(Fold(name.Trim()));

    public void Apply(MarkdownDocument document)
    {
        if (_keys.Count == 0)
        {
            return;
        }

        foreach (var container in document.Descendants<CustomContainer>().Where(ImageBlockRenderer.IsPlace))
        {
            var name = string.IsNullOrWhiteSpace(container.Arguments)
                ? HeadingName(container.OfType<HeadingBlock>().FirstOrDefault())
                : container.Arguments;
            if (Find(name) is { } place)
            {
                container.SetData(PlaceKey, place);
            }
        }

        foreach (var heading in document.Descendants<HeadingBlock>().ToList())
        {
            var place = heading.Parent is CustomContainer { } parent && ImageBlockRenderer.IsPlace(parent)
                ? parent.GetData(PlaceKey) as BlogPlaceRef
                : Find(HeadingName(heading));
            if (place is not null && heading.Inline is { } inline && !inline.Descendants<LinkInline>().Any())
            {
                var link = new LinkInline(place.Url, string.Empty) { IsClosed = true };
                foreach (var child in inline.ToList())
                {
                    child.Remove();
                    link.AppendChild(child);
                }

                inline.AppendChild(link);
            }
        }

        var linked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var paragraph in document.Descendants<ParagraphBlock>().ToList())
        {
            var own = paragraph.Parent is CustomContainer card ? (card.GetData(PlaceKey) as BlogPlaceRef)?.Url : null;
            foreach (var literal in paragraph.Inline?.Descendants<LiteralInline>().ToList() ?? [])
            {
                if (!IsInsideLink(literal))
                {
                    LinkMentions(literal, linked, own);
                }
            }
        }
    }

    private void LinkMentions(LiteralInline literal, HashSet<string> linked, string? own)
    {
        var text = literal.Content.ToString();
        var folded = Fold(text);
        var matches = new List<(int Start, int Length, BlogPlaceRef Place)>();
        var taken = new bool[folded.Length];
        if (folded.Length != text.Length)
        {
            return; // Texto con caracteres combinados: las posiciones no coinciden.
        }

        foreach (var (key, place) in _keys)
        {
            for (var at = folded.IndexOf(key, StringComparison.Ordinal); at >= 0; at = folded.IndexOf(key, at + 1, StringComparison.Ordinal))
            {
                var end = at + key.Length;
                if ((at > 0 && char.IsLetterOrDigit(folded[at - 1])) || (end < folded.Length && char.IsLetterOrDigit(folded[end])) ||
                    taken.AsSpan(at, key.Length).Contains(true))
                {
                    continue;
                }

                // Aunque no se enlace, el tramo queda ocupado para que no coincida dentro un nombre más corto.
                taken.AsSpan(at, key.Length).Fill(true);
                if (place.Url != own)
                {
                    matches.Add((at, key.Length, place));
                }
            }
        }

        var cursor = 0;
        Inline anchor = literal;
        foreach (var (start, length, place) in matches.OrderBy(m => m.Start))
        {
            if (!linked.Add(place.Url))
            {
                continue;
            }

            anchor = Insert(anchor, new LiteralInline(text[cursor..start]));
            var link = new LinkInline(place.Url, string.Empty) { IsClosed = true };
            link.AppendChild(new LiteralInline(text.Substring(start, length)));
            anchor = Insert(anchor, link);
            cursor = start + length;
        }

        if (cursor > 0)
        {
            Insert(anchor, new LiteralInline(text[cursor..]));
            literal.Remove();
        }
    }

    /// <summary>Texto del título sin la numeración de las listas ("3. Las Bóvedas" → "Las Bóvedas").</summary>
    private static string HeadingName(HeadingBlock? heading) =>
        BlogMarkdownProcessor.InlineText(heading?.Inline).TrimStart('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.', ' ');

    private static Inline Insert(Inline anchor, Inline next)
    {
        anchor.InsertAfter(next);
        return next;
    }

    private static bool IsInsideLink(Inline inline)
    {
        for (var parent = inline.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is LinkInline)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>"Playa Blanca (Barú)" también se menciona como "Playa Blanca", y "Barrio Getsemaní" como "Getsemaní".</summary>
    private static IEnumerable<string> Keys(string name)
    {
        var key = Fold(name.Trim());
        yield return key;
        var parenthesis = key.IndexOf(" (", StringComparison.Ordinal);
        if (parenthesis > 0)
        {
            yield return key[..parenthesis];
        }

        if (key.StartsWith(NeighborhoodPrefix, StringComparison.Ordinal))
        {
            yield return key[NeighborhoodPrefix.Length..];
        }
    }

    /// <summary>Minúsculas y sin tildes; conserva la longitud en texto compuesto (NFC).</summary>
    private static string Fold(string value) => TextUtils.RemoveDiacritics(value).ToLowerInvariant();
}
