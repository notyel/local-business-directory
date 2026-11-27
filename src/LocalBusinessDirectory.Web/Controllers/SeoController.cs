using System.Text;
using System.Xml;
using LocalBusinessDirectory.Application.Seo;
using LocalBusinessDirectory.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Web.Controllers;

[Route("")]
public sealed class SeoController(ISeoService seo, IOptions<AppOptions> options, IMemoryCache cache) : Controller
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);
    private string BaseUrl => options.Value.BaseUrl.TrimEnd('/');

    [HttpGet("robots.txt")]
    public IActionResult Robots()
    {
        var text = new StringBuilder()
            .AppendLine("User-agent: *")
            .AppendLine("Allow: /")
            .AppendLine("Disallow: /admin")
            .AppendLine("Disallow: /cuenta")
            .AppendLine("Disallow: /perfil")
            .AppendLine("Disallow: /mis-negocios")
            .AppendLine("Disallow: /mis-pagos")
            .AppendLine("Disallow: /favoritos")
            .AppendLine("Disallow: /a/")
            .AppendLine("Disallow: /anuncios/")
            .AppendLine("Disallow: /buscar/resultados")
            .AppendLine("Disallow: /*?*orden=")
            .AppendLine("Disallow: /*?*lat=")
            .AppendLine($"Sitemap: {BaseUrl}/sitemap.xml")
            .ToString();
        return Content(text, "text/plain", Encoding.UTF8);
    }

    [HttpGet("sitemap.xml")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var xml = await cache.GetOrCreateAsync("sitemap:index", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            var count = await seo.GetBusinessSitemapCountAsync(cancellationToken);
            return Write(w =>
            {
                w.WriteStartElement("sitemapindex", Ns);
                WriteSitemap(w, $"{BaseUrl}/sitemaps/directorio.xml");
                for (var i = 1; i <= count; i++)
                {
                    WriteSitemap(w, $"{BaseUrl}/sitemaps/negocios-{i}.xml");
                }

                w.WriteEndElement();
            });
        });
        return Content(xml!, "application/xml", Encoding.UTF8);
    }

    [HttpGet("sitemaps/directorio.xml")]
    public async Task<IActionResult> DirectorySitemap(CancellationToken cancellationToken)
    {
        var xml = await cache.GetOrCreateAsync("sitemap:directory", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return UrlSet(await seo.GetDirectoryUrlsAsync(cancellationToken));
        });
        return Content(xml!, "application/xml", Encoding.UTF8);
    }

    [HttpGet("sitemaps/negocios-{page:int}.xml")]
    public async Task<IActionResult> BusinessSitemap(int page, CancellationToken cancellationToken)
    {
        if (page < 1 || page > await seo.GetBusinessSitemapCountAsync(cancellationToken))
        {
            return NotFound();
        }

        var xml = await cache.GetOrCreateAsync($"sitemap:businesses:{page}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return UrlSet(await seo.GetBusinessUrlsAsync(page, cancellationToken));
        });
        return Content(xml!, "application/xml", Encoding.UTF8);
    }

    private const string Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private string UrlSet(IEnumerable<SitemapUrl> urls) => Write(w =>
    {
        w.WriteStartElement("urlset", Ns);
        foreach (var url in urls)
        {
            w.WriteStartElement("url", Ns);
            w.WriteElementString("loc", Ns, BaseUrl + url.Path);
            if (url.LastModified is { } modified)
            {
                w.WriteElementString("lastmod", Ns, modified.ToString("yyyy-MM-dd"));
            }

            w.WriteEndElement();
        }

        w.WriteEndElement();
    });

    private static void WriteSitemap(XmlWriter w, string loc)
    {
        w.WriteStartElement("sitemap", Ns);
        w.WriteElementString("loc", Ns, loc);
        w.WriteEndElement();
    }

    private static string Write(Action<XmlWriter> body)
    {
        var builder = new StringBuilder();
        using (var writer = XmlWriter.Create(builder, new XmlWriterSettings { Indent = false, Encoding = Encoding.UTF8 }))
        {
            writer.WriteStartDocument();
            body(writer);
            writer.WriteEndDocument();
        }

        return builder.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\"");
    }
}
