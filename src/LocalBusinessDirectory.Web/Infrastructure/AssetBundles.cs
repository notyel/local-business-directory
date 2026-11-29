using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Caching.Memory;

namespace LocalBusinessDirectory.Web.Infrastructure;

// Carga de CSS y JS por vista (docs/development/frontend-architecture.md, «CSS y JS por vista»).
// _Layout solo carga lo general (css/site.css y js/app.js); cada vista pide lo suyo en @section Styles / @section Scripts:
//
//   @section Styles  { <css-bundle files="~/css/features/listing-cards.css, ~/css/features/reviews.css" /> }
//   @section Scripts { <js-modules files="~/js/features/favorites.js, ~/js/features/review-photos.js" /> }

/// <summary>
/// Une varias hojas de <c>wwwroot</c> en un solo archivo servido en <c>/bundles/{hash}.css</c>: cada &lt;link&gt;
/// bloquea el renderizado, así que en producción una vista con varias hojas descarga una sola. El hash sale del
/// contenido (caché de un año, inmutable) y se recalcula si cambia cualquier hoja. Las hojas deben usar rutas
/// absolutas en url(), porque se sirven desde otra carpeta.
/// </summary>
public sealed class CssBundles(IWebHostEnvironment environment, IMemoryCache cache)
{
    public const string PathPrefix = "/bundles/";

    private readonly ConcurrentDictionary<string, byte[]> contentByHash = new(StringComparer.Ordinal);

    public string GetUrl(IReadOnlyList<string> paths) =>
        cache.GetOrCreate(("css-bundle", string.Join('|', paths)), entry =>
        {
            entry.AddExpirationToken(environment.WebRootFileProvider.Watch("css/**/*.css"));
            var css = new StringBuilder();
            foreach (var path in paths)
            {
                var file = environment.WebRootFileProvider.GetFileInfo(path);
                if (!file.Exists)
                {
                    throw new FileNotFoundException($"La hoja de estilo '{path}' del bundle no existe en wwwroot.");
                }

                using var reader = new StreamReader(file.CreateReadStream());
                css.Append("/* ").Append(path).AppendLine(" */");
                css.AppendLine(reader.ReadToEnd());
            }

            var bytes = Encoding.UTF8.GetBytes(css.ToString());
            var hash = Convert.ToHexString(SHA256.HashData(bytes))[..16].ToLowerInvariant();
            contentByHash.TryAdd(hash, bytes);
            return $"{PathPrefix}{hash}.css";
        })!;

    public bool TryGetContent(string hash, out byte[] content) => contentByHash.TryGetValue(hash, out content!);

    internal static IReadOnlyList<string> ParseFiles(string files) =>
        files.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.TrimStart('~'))
            .ToList();
}

/// <summary>Sirve los CSS agrupados por <see cref="CssBundleTagHelper"/> en <c>/bundles/{hash}.css</c>.</summary>
public sealed class CssBundleMiddleware(RequestDelegate next, CssBundles bundles)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        if (path is null || !path.StartsWith(CssBundles.PathPrefix, StringComparison.Ordinal) || !path.EndsWith(".css", StringComparison.Ordinal))
        {
            await next(context);
            return;
        }

        if (!bundles.TryGetContent(path[CssBundles.PathPrefix.Length..^4], out var content))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = "text/css; charset=utf-8";
        context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        context.Response.ContentLength = content.Length;
        await context.Response.Body.WriteAsync(content);
    }
}

/// <summary>
/// <c>&lt;css-bundle files="~/css/features/a.css, ~/css/features/b.css" /&gt;</c>: en producción un solo &lt;link&gt;
/// al bundle; en desarrollo un &lt;link&gt; versionado por hoja, para depurar cada una y que la recarga en caliente
/// las detecte.
/// </summary>
[HtmlTargetElement("css-bundle", Attributes = "files", TagStructure = TagStructure.WithoutEndTag)]
public sealed class CssBundleTagHelper(IWebHostEnvironment environment, IFileVersionProvider versions, CssBundles bundles) : TagHelper
{
    public string Files { get; set; } = string.Empty;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        var paths = CssBundles.ParseFiles(Files);
        var pathBase = ViewContext.HttpContext.Request.PathBase;
        var hrefs = environment.IsDevelopment()
            ? paths.Select(p => versions.AddFileVersionToPath(pathBase, pathBase + p))
            : [pathBase + bundles.GetUrl(paths)];

        foreach (var href in hrefs)
        {
            output.Content.AppendHtml("<link rel=\"stylesheet\" href=\"").Append(href).AppendHtml("\" />\n");
        }
    }
}

/// <summary>
/// <c>&lt;js-modules files="~/js/features/a.js, ~/js/features/b.js" /&gt;</c>: un
/// <c>&lt;script type="module"&gt;</c> por archivo, versionado y con el nonce de la CSP. Los módulos ES se evalúan una
/// sola vez aunque dos vistas (o una vista y su layout) pidan el mismo archivo, y sus <c>import</c> se resuelven con el
/// mapa de importación versionado de <see cref="ScriptImportMap"/>.
/// </summary>
[HtmlTargetElement("js-modules", Attributes = "files", TagStructure = TagStructure.WithoutEndTag)]
public sealed class JsModulesTagHelper(IFileVersionProvider versions) : TagHelper
{
    public string Files { get; set; } = string.Empty;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        var http = ViewContext.HttpContext;
        var nonce = http.CspNonce();
        foreach (var path in CssBundles.ParseFiles(Files))
        {
            var src = versions.AddFileVersionToPath(http.Request.PathBase, http.Request.PathBase + path);
            output.Content.AppendHtml("<script type=\"module\" src=\"").Append(src)
                .AppendHtml("\" nonce=\"").Append(nonce).AppendHtml("\"></script>\n");
        }
    }
}
