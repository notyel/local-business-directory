using System.Text;
using LocalBusinessDirectory.Application.Content;
using LocalBusinessDirectory.Web.Infrastructure;
using LocalBusinessDirectory.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Web.Controllers;

/// <summary>
/// Blog público. Las páginas consultan solo las tablas indexadas (<see cref="IBlogService"/>); los archivos Markdown
/// los lleva a la base <see cref="IBlogIndexer"/> en segundo plano.
/// </summary>
/// <param name="blog">Dependencia <see cref="IBlogService"/>.</param>
/// <param name="app">Opciones <see cref="AppOptions"/>.</param>
[Route("blog")]
public sealed class BlogController(IBlogService blog, IOptions<AppOptions> app) : AppController
{
    private readonly IBlogService _blog = blog ?? throw new ArgumentNullException(nameof(blog));
    private readonly IOptions<AppOptions> _app = app ?? throw new ArgumentNullException(nameof(app));

    private const string MarkdownSuffix = ".md";

    private string SiteName => _app.Value.SiteName;
    private string BaseUrl => _app.Value.BaseUrl.TrimEnd('/');

    /// <summary>Muestra la portada del blog.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        var home = await _blog.GetHomeAsync(page, cancellationToken);
        if (page > 1 && home.Posts.Count == 0)
        {
            return NotFound();
        }

        ViewData["Title"] = page == 1 ? $"Blog de {SiteName}: guías para negocios locales" : $"Blog de {SiteName} · página {page}";
        ViewData["Description"] = "Guías prácticas para dueños de negocio en Colombia: cómo atraer clientes desde Google, mejorar tu ficha, conseguir reseñas y vender más en tu barrio.";
        ViewData["Canonical"] = PageUrl(BlogPaths.Home, page);
        return View("Index", new BlogListViewModel
        {
            Heading = "Guías para hacer crecer tu negocio local",
            Intro = "Ideas probadas para que más clientes te encuentren, te contacten y vuelvan.",
            Posts = home.Page,
            PageUrl = p => PageUrl(BlogPaths.Home, p),
            Categories = home.Categories,
            Tags = home.Tags,
            FeatureFirst = page == 1,
            Breadcrumbs = [new("Inicio", "/"), new("Blog", null)]
        });
    }

    /// <summary>Busca artículos.</summary>
    /// <param name="q">Texto buscado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("buscar")]
    public async Task<IActionResult> Search([FromQuery] string? q, [FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        var text = BlogService.Normalize(q);
        if (text is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _blog.SearchAsync(text, page, cancellationToken);
        ViewData["Title"] = $"Resultados para «{text}» en el blog";
        ViewData["Robots"] = "noindex,follow";
        ViewData["Canonical"] = "/blog/buscar";
        return View("Index", new BlogListViewModel
        {
            Eyebrow = "Búsqueda en el blog",
            Heading = result.IsFuzzy ? $"No encontramos «{text}», ¿quisiste decir…?" : $"Resultados para «{text}»",
            Intro = result.IsFuzzy ? "Estos artículos tienen títulos parecidos." : null,
            Posts = result.Page,
            PageUrl = p => $"/blog/buscar?q={Uri.EscapeDataString(text)}" + (p > 1 ? $"&pagina={p}" : string.Empty),
            Categories = result.Categories,
            Query = text,
            IsFuzzy = result.IsFuzzy,
            Breadcrumbs = [new("Inicio", "/"), new("Blog", BlogPaths.Home), new("Búsqueda", null)]
        });
    }

    /// <summary>Muestra los artículos de una categoría.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("categoria/{slug}")]
    public async Task<IActionResult> Category(string slug, [FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        var category = await _blog.GetCategoryAsync(slug, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        var path = BlogPaths.Category(category.Slug);
        if (!string.Equals(Request.Path.Value, path, StringComparison.Ordinal))
        {
            return RedirectPermanent(path + Request.QueryString);
        }

        var listing = await _blog.ListAsync(new BlogQuery(CategorySlug: category.Slug), page, cancellationToken);
        if (listing.Page.Items.Count == 0 && listing.Page.Page > 1)
        {
            return NotFound();
        }

        ViewData["Title"] = $"{category.Name}: guías y consejos";
        ViewData["Description"] = $"Artículos del blog de {SiteName} sobre {category.Name.ToLowerInvariant()} para negocios locales de Colombia.";
        ViewData["Canonical"] = PageUrl(path, listing.Page.Page);
        return View("Index", new BlogListViewModel
        {
            Eyebrow = "Categoría",
            Heading = category.Name,
            Posts = listing.Page,
            PageUrl = p => PageUrl(path, p),
            Categories = listing.Categories,
            ActiveCategory = category.Slug,
            Breadcrumbs = [new("Inicio", "/"), new("Blog", BlogPaths.Home), new(category.Name, null)]
        });
    }

    /// <summary>Muestra los artículos de una etiqueta.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("etiqueta/{slug}")]
    public async Task<IActionResult> Tag(string slug, [FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        var tag = await _blog.GetTagAsync(slug, cancellationToken);
        if (tag is null)
        {
            return NotFound();
        }

        var path = BlogPaths.Tag(tag.Slug);
        var listing = await _blog.ListAsync(new BlogQuery(TagSlug: tag.Slug), page, cancellationToken);
        ViewData["Title"] = $"Artículos sobre {tag.Name}";
        ViewData["Description"] = $"Artículos del blog de {SiteName} con la etiqueta {tag.Name}.";
        ViewData["Canonical"] = PageUrl(path, listing.Page.Page);
        // Las etiquetas repiten artículos de las categorías: se rastrean, pero no compiten en los resultados.
        ViewData["Robots"] = "noindex,follow";
        return View("Index", new BlogListViewModel
        {
            Eyebrow = "Etiqueta",
            Heading = $"#{tag.Name}",
            Posts = listing.Page,
            PageUrl = p => PageUrl(path, p),
            Categories = listing.Categories,
            Breadcrumbs = [new("Inicio", "/"), new("Blog", BlogPaths.Home), new($"#{tag.Name}", null)]
        });
    }

    /// <summary>Muestra los artículos de un autor.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("autor/{slug}")]
    public async Task<IActionResult> Author(string slug, [FromQuery(Name = "pagina")] int page, CancellationToken cancellationToken)
    {
        var author = await _blog.GetAuthorAsync(slug, cancellationToken);
        if (author is null)
        {
            return NotFound();
        }

        var listing = await _blog.ListAsync(new BlogQuery(AuthorSlug: author.Slug), page, cancellationToken);
        ViewData["Title"] = string.IsNullOrEmpty(author.JobTitle) ? author.Name : $"{author.Name}, {author.JobTitle}";
        ViewData["Description"] = $"{author.Bio} Artículos que ha escrito en el blog de {SiteName}.".Trim();
        ViewData["Canonical"] = PageUrl(author.Url, listing.Page.Page);
        ViewData["OgType"] = "profile";
        if (author.Image is { Length: > 0 } image)
        {
            ViewData["OgImage"] = image;
        }

        return View("Index", new BlogListViewModel
        {
            Eyebrow = "Autor",
            Heading = author.Name,
            Posts = listing.Page,
            PageUrl = p => PageUrl(author.Url, p),
            Categories = listing.Categories,
            Author = author,
            Breadcrumbs = [new("Inicio", "/"), new("Blog", BlogPaths.Home), new(author.Name, null)]
        });
    }

    /// <summary>
    /// Artículo. El slug es único, así que la fecha de la URL solo se valida: cualquier variante (ceros a la izquierda,
    /// mayúsculas, fecha vieja tras cambiar la de publicación) redirige con 301 a la canónica. Con <c>.md</c> al final
    /// se sirve el Markdown del artículo (para asistentes de IA y lectores de texto).
    /// </summary>
    /// <param name="year">Año.</param>
    /// <param name="month">Mes.</param>
    /// <param name="day">Día.</param>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("{year:int}/{month:int}/{day:int}/{slug}")]
    public async Task<IActionResult> Post(int year, int month, int day, string slug, CancellationToken cancellationToken)
    {
        var markdown = slug.EndsWith(MarkdownSuffix, StringComparison.OrdinalIgnoreCase);
        var post = await _blog.GetPostAsync(markdown ? slug[..^MarkdownSuffix.Length] : slug, cancellationToken);
        if (post is null)
        {
            return NotFound();
        }

        var s = post.Summary;
        var path = s.Url + (markdown ? MarkdownSuffix : string.Empty);
        if (!string.Equals(Request.Path.Value, path, StringComparison.Ordinal))
        {
            return RedirectPermanent(path);
        }

        if (markdown)
        {
            return s.IsScheduled ? NotFound() : Content(ToMarkdown(post), "text/markdown; charset=utf-8", Encoding.UTF8);
        }

        ViewData["Title"] = s.Title.Length <= 44 ? $"{s.Title} | Blog {SiteName}" : s.Title;
        ViewData["Description"] = s.Description;
        ViewData["Canonical"] = s.Url;
        ViewData["OgType"] = "article";
        ViewData["OgImageAlt"] = s.ImageAlt ?? s.Title;
        if (post.HeroImage is { Length: > 0 } hero)
        {
            ViewData["OgImage"] = hero;
        }

        if (s.IsScheduled)
        {
            // Los programados solo se ven en desarrollo (Blog:ShowScheduled) y nunca deben indexarse.
            ViewData["Robots"] = "noindex,nofollow";
        }

        var breadcrumbs = new List<BreadcrumbItem> { new("Inicio", "/"), new("Blog", BlogPaths.Home) };
        if (s.CategorySlug is { } categorySlug)
        {
            breadcrumbs.Add(new(s.CategoryName!, BlogPaths.Category(categorySlug)));
        }

        breadcrumbs.Add(new(s.Title, null));
        return View("Post", new BlogPostViewModel { Post = post, AbsoluteUrl = BaseUrl + s.Url, Breadcrumbs = breadcrumbs });
    }

    private string ToMarkdown(BlogPostDetail post)
    {
        var s = post.Summary;
        return new StringBuilder()
            .AppendLine($"# {s.Title}")
            .AppendLine()
            .AppendLine($"> {s.Description}")
            .AppendLine()
            .AppendLine($"Publicado el {s.PublishedOn:yyyy-MM-dd}{(s.WasUpdated ? $", actualizado el {s.UpdatedOn:yyyy-MM-dd}" : string.Empty)} por {s.AuthorName}. Fuente: {BaseUrl}{s.Url}")
            .AppendLine()
            .AppendLine(post.Markdown)
            .ToString();
    }

    private static string PageUrl(string path, int page) => page > 1 ? $"{path}?pagina={page}" : path;
}
