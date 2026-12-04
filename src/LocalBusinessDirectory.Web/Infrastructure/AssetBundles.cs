using LocalBusinessDirectory.Web.Resources;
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
/// <param name="environment">Dependencia <see cref="IWebHostEnvironment"/>.</param>
/// <param name="cache">Dependencia <see cref="IMemoryCache"/>.</param>
public sealed class CssBundles(IWebHostEnvironment environment, IMemoryCache cache) : ICssBundles
{
    private readonly IWebHostEnvironment _environment = environment ?? throw new ArgumentNullException(nameof(environment));
    private readonly IMemoryCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));

    /// <summary>Prefijo de la ruta.</summary>
    public const string PathPrefix = "/bundles/";

    private readonly ConcurrentDictionary<string, byte[]> contentByHash = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public string GetUrl(IReadOnlyList<string> paths) =>
        _cache.GetOrCreate(("css-bundle", string.Join('|', paths)), entry =>
        {
            entry.AddExpirationToken(_environment.WebRootFileProvider.Watch("css/**/*.css"));
            var css = new StringBuilder();
            foreach (var path in paths)
            {
                var file = _environment.WebRootFileProvider.GetFileInfo(path);
                if (!file.Exists)
                {
                    throw new FileNotFoundException(ErrorMessages.Format(ErrorMessages.LaHojaDeEstiloDelBundleNoExiste, path));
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

    /// <inheritdoc />
    public bool TryGetContent(string hash, out byte[] content) => contentByHash.TryGetValue(hash, out content!);

    internal static IReadOnlyList<string> ParseFiles(string files) =>
        files.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.TrimStart('~'))
            .ToList();
}

/// <summary>Sirve los CSS agrupados por <see cref="CssBundleTagHelper"/> en <c>/bundles/{hash}.css</c>.</summary>
/// <param name="next">Siguiente elemento de la cadena.</param>
/// <param name="bundles">Dependencia <see cref="ICssBundles"/>.</param>
public sealed class CssBundleMiddleware(RequestDelegate next, ICssBundles bundles)
{
    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));
    private readonly ICssBundles _bundles = bundles ?? throw new ArgumentNullException(nameof(bundles));

    /// <summary>Procesa la petición.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        if (path is null || !path.StartsWith(CssBundles.PathPrefix, StringComparison.Ordinal) || !path.EndsWith(".css", StringComparison.Ordinal))
        {
            await _next(context);
            return;
        }

        if (!_bundles.TryGetContent(path[CssBundles.PathPrefix.Length..^4], out var content))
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
/// <param name="environment">Dependencia <see cref="IWebHostEnvironment"/>.</param>
/// <param name="versions">Dependencia <see cref="IFileVersionProvider"/>.</param>
/// <param name="bundles">Dependencia <see cref="ICssBundles"/>.</param>
[HtmlTargetElement("css-bundle", Attributes = "files", TagStructure = TagStructure.WithoutEndTag)]
public sealed class CssBundleTagHelper(IWebHostEnvironment environment, IFileVersionProvider versions, ICssBundles bundles) : TagHelper
{
    private readonly IWebHostEnvironment _environment = environment ?? throw new ArgumentNullException(nameof(environment));
    private readonly IFileVersionProvider _versions = versions ?? throw new ArgumentNullException(nameof(versions));
    private readonly ICssBundles _bundles = bundles ?? throw new ArgumentNullException(nameof(bundles));

    /// <summary>Archivos, separados por coma.</summary>
    public string Files { get; set; } = string.Empty;

    /// <summary>Contexto de la vista.</summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        var paths = CssBundles.ParseFiles(Files);
        var pathBase = ViewContext.HttpContext.Request.PathBase;
        var hrefs = _environment.IsDevelopment()
            ? paths.Select(p => _versions.AddFileVersionToPath(pathBase, pathBase + p))
            : [pathBase + _bundles.GetUrl(paths)];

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
/// <param name="versions">Dependencia <see cref="IFileVersionProvider"/>.</param>
[HtmlTargetElement("js-modules", Attributes = "files", TagStructure = TagStructure.WithoutEndTag)]
public sealed class JsModulesTagHelper(IFileVersionProvider versions) : TagHelper
{
    private readonly IFileVersionProvider _versions = versions ?? throw new ArgumentNullException(nameof(versions));

    /// <summary>Archivos, separados por coma.</summary>
    public string Files { get; set; } = string.Empty;

    /// <summary>Contexto de la vista.</summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        var http = ViewContext.HttpContext;
        var nonce = http.CspNonce();
        foreach (var path in CssBundles.ParseFiles(Files))
        {
            var src = _versions.AddFileVersionToPath(http.Request.PathBase, http.Request.PathBase + path);
            output.Content.AppendHtml("<script type=\"module\" src=\"").Append(src)
                .AppendHtml("\" nonce=\"").Append(nonce).AppendHtml("\"></script>\n");
        }
    }
}
