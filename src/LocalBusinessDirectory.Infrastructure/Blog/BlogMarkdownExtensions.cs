using System.Globalization;
using Markdig;
using Markdig.Extensions.CustomContainers;
using Markdig.Extensions.Tables;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace LocalBusinessDirectory.Infrastructure.Blog;

/// <summary>
/// Bloques de imágenes en medio de un artículo, escritos como contenedores de Markdig:
/// <code>
/// :::imagen-mosaico
/// ![Texto alternativo](/img/blog/foto.webp "Pie de foto | Autor · CC BY-SA 4.0"){fuente="https://…"}
/// :::
/// </code>
/// <c>imagen-horizontal</c> ocupa el ancho del texto, <c>imagen-vertical</c> va centrada y angosta, <c>imagen-columnas</c>
/// reparte de 2 a 4 imágenes lado a lado, <c>imagen-panoramica</c> es apaisada, <c>imagen-mosaico</c> agranda la primera
/// foto (de 2 a 5) e <c>imagen-carrusel</c> las desliza. El título de la imagen es su pie de foto; después de <c>|</c> va
/// el crédito y <c>{fuente="…"}</c> es su enlace de atribución. El tamaño (<c>pequena</c>, <c>mediana</c>, <c>grande</c>)
/// es opcional. Todas abren el visor de fotos. <c>:::lugar Nombre</c> es la tarjeta de un lugar: fotos y texto, con el
/// enlace a su ficha si está registrado (<see cref="BlogPlaceLinks"/>).
/// </summary>
internal sealed class ImageBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline)
    {
    }

    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
    {
        if (renderer is not HtmlRenderer htmlRenderer)
        {
            return;
        }

        var imageRenderer = new ImageBlockRenderer();
        if (!htmlRenderer.ObjectRenderers.Replace<HtmlCustomContainerRenderer>(imageRenderer))
        {
            htmlRenderer.ObjectRenderers.Add(imageRenderer);
        }
    }
}

internal sealed class ImageBlockRenderer : HtmlCustomContainerRenderer
{
    private const int MaxColumns = 4;
    private const int MaxMosaic = 5;
    private const string PlaceInfo = "lugar";

    internal static bool IsPlace(CustomContainer container) => string.Equals(container.Info, PlaceInfo, StringComparison.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> Layouts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["imagen-horizontal"] = "horizontal",
        ["imagen-vertical"] = "vertical",
        ["imagen-columnas"] = "columns",
        ["imagen-panoramica"] = "panorama",
        ["imagen-mosaico"] = "mosaic",
        ["imagen-carrusel"] = "carousel"
    };

    private static readonly Dictionary<string, string> Sizes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pequena"] = "sm",
        ["pequeña"] = "sm",
        ["mediana"] = "md",
        ["grande"] = "lg"
    };

    protected override void Write(HtmlRenderer renderer, CustomContainer obj)
    {
        if (IsPlace(obj) && renderer.EnableHtmlForBlock)
        {
            WritePlace(renderer, obj);
            return;
        }

        var images = Layouts.TryGetValue(obj.Info ?? string.Empty, out var layout)
            ? obj.Descendants<LinkInline>().Where(link => link.IsImage).ToList()
            : [];

        if (layout is null || images.Count == 0 || !renderer.EnableHtmlForBlock)
        {
            base.Write(renderer, obj);
            return;
        }

        var modifier = layout switch
        {
            "columns" => " blog-media--cols-" + Math.Clamp(images.Count, 2, MaxColumns).ToString(CultureInfo.InvariantCulture),
            "mosaic" => " blog-media--mosaic-" + Math.Clamp(images.Count, 1, MaxMosaic).ToString(CultureInfo.InvariantCulture),
            _ => string.Empty
        };
        if (Sizes.TryGetValue(obj.Arguments?.Trim() ?? string.Empty, out var size))
        {
            modifier += " blog-media--" + size;
        }

        if (layout == "carousel")
        {
            WriteCarousel(renderer, images, modifier);
            return;
        }

        WriteFigures(renderer, images, layout, modifier);
    }

    private static void WriteFigures(HtmlRenderer renderer, List<LinkInline> images, string layout, string modifier)
    {
        renderer.EnsureLine();
        renderer.Write("<div class=\"blog-media blog-media--").Write(layout).Write(modifier).WriteLine("\">");
        foreach (var image in images)
        {
            WriteFigure(renderer, image);
        }

        renderer.WriteLine("</div>");
    }

    private static void WriteCarousel(HtmlRenderer renderer, List<LinkInline> images, string modifier)
    {
        var total = images.Count.ToString(CultureInfo.InvariantCulture);
        renderer.EnsureLine();
        renderer.Write("<div class=\"blog-media blog-media--carousel").Write(modifier).WriteLine("\" data-gallery-carousel>");
        renderer.WriteLine("<div class=\"blog-carousel__track\" data-gallery-track tabindex=\"0\" role=\"group\" aria-label=\"Galería de fotos\">");
        foreach (var image in images)
        {
            WriteFigure(renderer, image, " data-gallery-slide");
        }

        renderer.WriteLine("</div>");
        if (images.Count > 1)
        {
            renderer.WriteLine("<div class=\"blog-carousel__bar\"><button type=\"button\" data-gallery-prev aria-label=\"Foto anterior\">‹</button>");
            renderer.Write("<span data-gallery-count>1 de ").Write(total).WriteLine("</span>");
            renderer.WriteLine("<button type=\"button\" data-gallery-next aria-label=\"Foto siguiente\">›</button></div>");
        }

        renderer.WriteLine("</div>");
    }

    /// <summary>Tarjeta de un lugar: los párrafos que solo tienen imágenes forman la galería; el resto es el texto.</summary>
    private static void WritePlace(HtmlRenderer renderer, CustomContainer obj)
    {
        var photoBlocks = obj.OfType<ParagraphBlock>().Where(IsImageOnly).ToList();
        var images = photoBlocks.SelectMany(p => p.Inline!.Descendants<LinkInline>()).Where(l => l.IsImage).ToList();
        renderer.EnsureLine();
        renderer.Write("<section class=\"blog-place\"").WriteLine(">");
        if (images.Count > 0)
        {
            WriteFigures(renderer, images, "mosaic", " blog-media--mosaic-" + Math.Clamp(images.Count, 1, MaxMosaic).ToString(CultureInfo.InvariantCulture));
        }

        renderer.WriteLine("<div class=\"blog-place__body\">");
        foreach (var block in obj.Where(b => b is not ParagraphBlock p || !photoBlocks.Contains(p)))
        {
            renderer.Render(block);
        }

        if (obj.GetData(BlogPlaceLinks.PlaceKey) is BlogPlaceRef place)
        {
            renderer.Write("<p class=\"blog-place__more\"><a class=\"blog-place__link\" href=\"");
            renderer.WriteEscapeUrl(place.Url);
            renderer.Write("\">Ver la ficha de ");
            renderer.WriteEscape(place.Name);
            renderer.WriteLine("</a></p>");
        }

        renderer.WriteLine("</div>");
        renderer.WriteLine("</section>");
    }

    private static bool IsImageOnly(ParagraphBlock paragraph) =>
        paragraph.Inline is { } inline && inline.Any(i => i is LinkInline { IsImage: true }) &&
        inline.All(i => i is LinkInline { IsImage: true } or LineBreakInline || (i is LiteralInline text && text.Content.ToString().Trim().Length == 0));

    private static void WriteFigure(HtmlRenderer renderer, LinkInline image, string attributes = "")
    {
        var url = image.GetDynamicUrl?.Invoke() ?? image.Url;
        var alt = string.Concat(image.Descendants<LiteralInline>().Select(l => l.Content.ToString()));
        var parts = (image.Title ?? string.Empty).Split('|', 2, StringSplitOptions.TrimEntries);
        var caption = parts[0];
        var credit = parts.Length > 1 ? parts[1] : string.Empty;
        var source = image.TryGetAttributes()?.Properties?.FirstOrDefault(p => p.Key == "fuente").Value;

        renderer.Write("<figure class=\"blog-media__item\"").Write(attributes).Write("><a class=\"blog-media__zoom\" href=\"");
        renderer.WriteEscapeUrl(url);
        renderer.Write("\" target=\"_blank\" rel=\"noopener\" data-photo-viewer=\"articulo\" data-caption=\"");
        renderer.WriteEscape(string.Join(" · Foto: ", new[] { caption, credit }.Where(t => t.Length > 0)));
        renderer.Write("\"><img src=\"");
        renderer.WriteEscapeUrl(url);
        renderer.Write("\" alt=\"");
        renderer.WriteEscape(alt);
        renderer.Write("\" loading=\"lazy\" decoding=\"async\" /></a>");
        if (caption.Length > 0 || credit.Length > 0)
        {
            renderer.Write("<figcaption>");
            renderer.WriteEscape(caption);
            if (credit.Length > 0)
            {
                renderer.Write(caption.Length > 0 ? " " : string.Empty).Write("<small class=\"blog-media__credit\">");
                var linked = Uri.TryCreate(source, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
                if (linked)
                {
                    renderer.Write("<a href=\"");
                    renderer.WriteEscapeUrl(uri!.AbsoluteUri);
                    renderer.Write("\" target=\"_blank\" rel=\"noopener nofollow\">");
                }

                renderer.Write("Foto: ");
                renderer.WriteEscape(credit);
                renderer.Write(linked ? "</a></small>" : "</small>");
            }

            renderer.Write("</figcaption>");
        }

        renderer.WriteLine("</figure>");
    }
}

/// <summary>
/// Ancho de las columnas de una tabla con una directiva en comentario HTML en la línea anterior:
/// <c>&lt;!-- ancho: 26 74 --&gt;</c>. Los valores son relativos y deben ser tantos como columnas; si no coinciden,
/// la tabla conserva su reparto automático.
/// </summary>
internal sealed class TableWidthExtension : IMarkdownExtension
{
    private const string Prefix = "ancho:";

    public void Setup(MarkdownPipelineBuilder pipeline) => pipeline.DocumentProcessed += ApplyWidths;

    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
    {
    }

    private static void ApplyWidths(MarkdownDocument document)
    {
        foreach (var table in document.Descendants<Table>())
        {
            if (table.Parent is not MarkdownDocument parent || parent.IndexOf(table) <= 0 ||
                parent[parent.IndexOf(table) - 1] is not HtmlBlock directive ||
                ParseWidths(string.Concat(directive.Lines)) is not { } widths)
            {
                continue;
            }

            var columns = table.OfType<TableRow>().FirstOrDefault(r => r.Count > 0)?.Count ?? 0;
            if (widths.Length != columns || columns > table.ColumnDefinitions.Count)
            {
                continue;
            }

            for (var i = 0; i < columns; i++)
            {
                table.ColumnDefinitions[i].Width = (float)widths[i];
            }
        }
    }

    internal static double[]? ParseWidths(string htmlBlock)
    {
        var content = htmlBlock.Trim();
        if (content.StartsWith("<!--", StringComparison.Ordinal))
        {
            content = content[4..];
        }

        if (content.EndsWith("-->", StringComparison.Ordinal))
        {
            content = content[..^3];
        }

        content = content.Trim();
        if (!content.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var values = new List<double>();
        foreach (var token in content[Prefix.Length..].Split([' ', '\t', ',', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            var number = token.EndsWith('%') ? token[..^1] : token;
            if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || value <= 0)
            {
                return null;
            }

            values.Add(value);
        }

        if (values.Count == 0)
        {
            return null;
        }

        var total = values.Sum();
        return values.Select(v => v / total * 100).ToArray();
    }
}
