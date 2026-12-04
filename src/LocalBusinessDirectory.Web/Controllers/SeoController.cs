using System.Text;
using System.Xml;
using LocalBusinessDirectory.Application.Content;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Seo;
using LocalBusinessDirectory.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Web.Controllers;

/// <summary>Mapas del sitio, robots y llms.txt.</summary>
/// <param name="seo">Dependencia <see cref="ISeoService"/>.</param>
/// <param name="options">Opciones.</param>
/// <param name="cache">Dependencia <see cref="IMemoryCache"/>.</param>
[Route("")]
public sealed class SeoController(ISeoService seo, IOptions<AppOptions> options, IMemoryCache cache) : Controller
{
    private readonly ISeoService _seo = seo ?? throw new ArgumentNullException(nameof(seo));
    private readonly IOptions<AppOptions> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly IMemoryCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));

    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);
    private string BaseUrl => _options.Value.BaseUrl.TrimEnd('/');

    /// <summary>Archivo robots.txt.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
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

    /// <summary>
    /// Resumen del sitio para asistentes de IA y motores generativos (convención llms.txt): qué es el directorio,
    /// sus secciones y los precios vigentes de los planes, para que respondan con datos correctos y citen la fuente.
    /// </summary>
    /// <param name="plans">Planes.</param>
    /// <param name="blog">Servicio del blog.</param>
    /// <param name="legal">Opciones legales.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("llms.txt")]
    public async Task<IActionResult> Llms([FromServices] IPlanAdminService plans, [FromServices] IBlogService blog, [FromServices] IOptions<LegalOptions> legal, CancellationToken cancellationToken)
    {
        var text = await _cache.GetOrCreateAsync("seo:llms", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            var site = _options.Value.SiteName;
            var activePlans = (await plans.ListPlansAsync(cancellationToken)).Where(p => p.IsActive).OrderBy(p => p.SortOrder).ToList();
            var offers = (await plans.ListOffersAsync(cancellationToken)).Where(o => o.IsActive).OrderBy(o => o.PriceCop).ToList();
            var paid = activePlans.Where(p => p.MonthlyPriceCop > 0).ToList();

            var sb = new StringBuilder()
                .AppendLine($"# {site}")
                .AppendLine()
                .AppendLine($"> {site} es un directorio comercial de Colombia para encontrar negocios, servicios y lugares de interés cerca de ti: dirección, horarios, teléfono, WhatsApp, ubicación en el mapa y reseñas de otros usuarios. Es un producto de Nakanaba (https://nakanaba.com).")
                .AppendLine()
                .AppendLine("- Idioma del sitio: español (Colombia). Cobertura: los 32 departamentos de Colombia y Bogotá D.C. Precios en pesos colombianos (COP).")
                .AppendLine("- Registrar y publicar un negocio es gratis. Los planes pagos amplían la ficha y dan visibilidad en las búsquedas.");
            if (paid.Count > 0)
            {
                sb.AppendLine($"- Planes para negocios: {string.Join(", ", activePlans.Select(p => p.MonthlyPriceCop == 0 ? (p.Name.Equals("Gratis", StringComparison.OrdinalIgnoreCase) ? p.Name : $"{p.Name} (gratis)") :$"{p.Name} ({Price(p.MonthlyPriceCop)} COP/mes)"))}. Se pagan por 1, 3, 6 o 12 meses y no se renuevan automáticamente.");
            }

            if (offers.Count > 0)
            {
                sb.AppendLine($"- Destacados en búsquedas: desde {Price(offers[0].PriceCop)} COP ({offers[0].Name}). Ubican el negocio en el bloque de destacados de las búsquedas de su municipio, departamento o de todo el país.");
            }

            if (!string.IsNullOrWhiteSpace(legal.Value.Email))
            {
                sb.AppendLine($"- Contacto: {legal.Value.Email}.");
            }

            sb.AppendLine()
                .AppendLine("## Directorio")
                .AppendLine()
                .AppendLine($"- [Inicio]({BaseUrl}/): Buscador de negocios, servicios y lugares cerca de ti.")
                .AppendLine($"- [Categorías]({BaseUrl}/categorias): Negocios por categoría: restaurantes, salud, belleza, hogar, tecnología y más.")
                .AppendLine($"- [Directorio por departamento]({BaseUrl}/directorio): Negocios por departamento, municipio y categoría (por ejemplo /directorio/bolivar/cartagena-de-indias).")
                .AppendLine($"- [Lugares de interés]({BaseUrl}/lugares): Monumentos, sitios históricos, plazas, parques, playas y museos con historia, horarios y cómo llegar.")
                .AppendLine()
                .AppendLine("## Blog")
                .AppendLine()
                .AppendLine($"- [Blog]({BaseUrl}/blog): Guías para dueños de negocios locales. Cada artículo tiene su versión en Markdown agregando .md al final de su URL.");
            foreach (var post in await blog.GetLatestAsync(10, cancellationToken))
            {
                sb.AppendLine($"- [{post.Title}]({BaseUrl}{post.Url}.md): {post.Description}");
            }

            sb.AppendLine()
                .AppendLine("## Para negocios")
                .AppendLine()
                .AppendLine($"- [Planes y precios]({BaseUrl}/planes): Plan gratis y planes pagos con precio mensual, comparativa, destacados por municipio, departamento o país y preguntas frecuentes.")
                .AppendLine()
                .AppendLine("## Legal")
                .AppendLine()
                .AppendLine($"- [Términos y condiciones]({BaseUrl}/terminos): Condiciones de uso, planes y pagos, retracto y reembolsos.")
                .AppendLine($"- [Política de datos personales]({BaseUrl}/privacidad): Tratamiento de datos según la Ley 1581 de 2012.")
                .AppendLine()
                .AppendLine("## Datos estructurados")
                .AppendLine()
                .AppendLine($"- [Sitemap]({BaseUrl}/sitemap.xml): Todas las fichas públicas de negocios y lugares. Cada ficha publica JSON-LD de schema.org (LocalBusiness o TouristAttraction) con dirección, coordenadas, horarios y calificación.");
            return sb.ToString();
        });
        return Content(text!, "text/plain", Encoding.UTF8);

        static string Price(long cop) => "$" + cop.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("es-CO"));
    }

    /// <summary>Índice de los mapas del sitio.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("sitemap.xml")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var xml = await _cache.GetOrCreateAsync("sitemap:index", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            var count = await _seo.GetBusinessSitemapCountAsync(cancellationToken);
            return Write(w =>
            {
                w.WriteStartElement("sitemapindex", Ns);
                WriteSitemap(w, $"{BaseUrl}/sitemaps/directorio.xml");
                WriteSitemap(w, $"{BaseUrl}/sitemaps/blog.xml");
                for (var i = 1; i <= count; i++)
                {
                    WriteSitemap(w, $"{BaseUrl}/sitemaps/negocios-{i}.xml");
                }

                w.WriteEndElement();
            });
        });
        return Content(xml!, "application/xml", Encoding.UTF8);
    }

    /// <summary>Mapa del sitio del directorio.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("sitemaps/directorio.xml")]
    public async Task<IActionResult> DirectorySitemap(CancellationToken cancellationToken)
    {
        var xml = await _cache.GetOrCreateAsync("sitemap:directory", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return UrlSet(await _seo.GetDirectoryUrlsAsync(cancellationToken));
        });
        return Content(xml!, "application/xml", Encoding.UTF8);
    }

    /// <summary>Artículos publicados del blog (los programados no entran hasta su fecha), más la portada y sus categorías.</summary>
    /// <param name="blog">Servicio del blog.</param>
    /// <param name="status">Estado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("sitemaps/blog.xml")]
    public async Task<IActionResult> BlogSitemap([FromServices] IBlogService blog, [FromServices] IBlogIndexStatus status, CancellationToken cancellationToken)
    {
        // La clave cambia con el día (programados que se publican) y con cada indexación de este proceso.
        var xml = await _cache.GetOrCreateAsync($"sitemap:blog:{blog.Today:yyyyMMdd}:{status.Version}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15);
            var posts = await blog.GetSitemapAsync(cancellationToken);
            var categories = (await blog.ListAsync(new BlogQuery(), 1, cancellationToken)).Categories;
            var urls = new List<SitemapUrl> { new(BlogPaths.Home, posts.Count > 0 ? posts.Max(p => p.LastModified).ToDateTime(TimeOnly.MinValue) : null) };
            urls.AddRange(categories.Select(c => new SitemapUrl(BlogPaths.Category(c.Slug), null)));
            urls.AddRange(posts.Select(p => new SitemapUrl(p.Path, p.LastModified.ToDateTime(TimeOnly.MinValue))));
            return UrlSet(urls);
        });
        return Content(xml!, "application/xml", Encoding.UTF8);
    }

    /// <summary>Mapa del sitio de negocios.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("sitemaps/negocios-{page:int}.xml")]
    public async Task<IActionResult> BusinessSitemap(int page, CancellationToken cancellationToken)
    {
        if (page < 1 || page > await _seo.GetBusinessSitemapCountAsync(cancellationToken))
        {
            return NotFound();
        }

        var xml = await _cache.GetOrCreateAsync($"sitemap:businesses:{page}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return UrlSet(await _seo.GetBusinessUrlsAsync(page, cancellationToken));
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

            if (url.Priority is { } priority)
            {
                w.WriteElementString("priority", Ns, priority.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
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
