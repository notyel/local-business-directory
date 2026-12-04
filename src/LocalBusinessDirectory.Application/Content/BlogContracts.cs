using LocalBusinessDirectory.Application.Common;

namespace LocalBusinessDirectory.Application.Content;

/// <summary>Configuración del blog (sección <c>Blog</c> de appsettings).</summary>
public sealed class BlogOptions
{
    public const string SectionName = "Blog";

    /// <summary>Carpeta del contenido, relativa a la raíz de la aplicación: <c>posts/{año}/MM-DD-slug.md</c> y <c>authors/{slug}.md</c>.</summary>
    public string ContentPath { get; set; } = "Content/Blog";

    /// <summary>Muestra los artículos programados (fecha futura) con su aviso; solo para revisarlos en desarrollo.</summary>
    public bool ShowScheduled { get; set; }

    /// <summary>Indexa al arrancar la aplicación (solo los archivos que cambiaron).</summary>
    public bool IndexOnStartup { get; set; } = true;

    /// <summary>Vuelve a indexar cuando cambia un archivo, sin reiniciar (sondeo: el hosting compartido no siempre notifica).</summary>
    public bool WatchForChanges { get; set; } = true;

    /// <summary>Revisión periódica de respaldo: detecta archivos nuevos y cambios en los valores de los marcadores (precios).</summary>
    public int RescanMinutes { get; set; } = 15;

    public int PageSize { get; set; } = 12;

    /// <summary>Firma de los artículos sin <c>author</c> en el front matter.</summary>
    public string DefaultAuthor { get; set; } = "Equipo Nayuba";
}

public static class BlogPaths
{
    public const string Home = "/blog";

    /// <summary>URL canónica: sin ceros a la izquierda (<c>/blog/2026/8/4/slug</c>), igual en enlaces y sitemap.</summary>
    public static string Post(DateOnly date, string slug) => $"/blog/{date.Year}/{date.Month}/{date.Day}/{slug}";

    public static string Category(string slug) => $"/blog/categoria/{slug}";
    public static string Tag(string slug) => $"/blog/etiqueta/{slug}";
    public static string Author(string slug) => $"/blog/autor/{slug}";
}

public sealed record BlogPostSummary(
    Guid Id,
    string Slug,
    string Title,
    string Description,
    DateOnly PublishedOn,
    DateOnly? UpdatedOn,
    string? CategoryName,
    string? CategorySlug,
    string AuthorName,
    string? AuthorSlug,
    string? ThumbnailImage,
    string? ImageAlt,
    int ReadingMinutes,
    bool IsScheduled)
{
    public string Url => BlogPaths.Post(PublishedOn, Slug);
    public bool WasUpdated => UpdatedOn is { } updated && updated > PublishedOn;
    public DateOnly LastModified => WasUpdated ? UpdatedOn!.Value : PublishedOn;
}

public sealed record BlogHeading(string Id, string Text, int Level);

public sealed record BlogTerm(string Slug, string Name, int PostCount = 0);

public sealed record BlogAuthorLink(string Label, string Url);

public sealed record BlogAuthorDto(string Slug, string Name, string JobTitle, string Bio, string? Image, IReadOnlyList<BlogAuthorLink> Links)
{
    public string Url => BlogPaths.Author(Slug);
}

public sealed record BlogPostDetail(
    BlogPostSummary Summary,
    string Html,
    string Markdown,
    string? HeroImage,
    string? UpdateNote,
    bool HideCta,
    bool HasCode,
    int WordCount,
    IReadOnlyList<BlogHeading> Toc,
    IReadOnlyList<BlogTerm> Tags,
    BlogAuthorDto? Author,
    IReadOnlyList<BlogPostSummary> Related);

/// <summary>Filtro de listados. <see cref="Text"/> activa la búsqueda de texto completo (ordenada por relevancia).</summary>
public sealed record BlogQuery(string? CategorySlug = null, string? TagSlug = null, string? AuthorSlug = null, string? Text = null);

public sealed record BlogIndexReport(
    DateTime StartedAt,
    TimeSpan Duration,
    int Added,
    int Updated,
    int Removed,
    int Unchanged,
    int Authors,
    IReadOnlyList<string> Errors,
    bool Skipped = false)
{
    public bool HasChanges => Added + Updated + Removed > 0;
}

public sealed record BlogIndexStats(int Posts, int Published, int Scheduled, int Categories, int Tags, int Authors, DateTime? LastIndexedAt);

public interface IBlogRepository
{
    /// <param name="today">Día actual en Colombia: lo posterior está programado.</param>
    /// <param name="includeScheduled">Incluye los programados (desarrollo).</param>
    Task<PagedResult<BlogPostSummary>> ListAsync(BlogQuery query, DateOnly today, bool includeScheduled, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Respaldo de la búsqueda para errores de escritura: títulos parecidos (trigramas).</summary>
    Task<IReadOnlyList<BlogPostSummary>> ListSimilarTitlesAsync(string text, DateOnly today, bool includeScheduled, int count, CancellationToken cancellationToken = default);

    Task<BlogPostDetail?> GetBySlugAsync(string slug, DateOnly today, bool includeScheduled, int relatedCount, CancellationToken cancellationToken = default);
    Task<BlogTerm?> GetCategoryAsync(string slug, CancellationToken cancellationToken = default);
    Task<BlogTerm?> GetTagAsync(string slug, CancellationToken cancellationToken = default);
    Task<BlogAuthorDto?> GetAuthorAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BlogTerm>> ListCategoriesAsync(DateOnly today, bool includeScheduled, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BlogTerm>> ListTopTagsAsync(DateOnly today, bool includeScheduled, int count, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(string Path, DateOnly LastModified)>> ListSitemapAsync(DateOnly today, CancellationToken cancellationToken = default);
    Task<BlogIndexStats> GetStatsAsync(DateOnly today, CancellationToken cancellationToken = default);
}

/// <summary>Sincroniza los archivos Markdown con las tablas del blog. Solo procesa los archivos cuya huella cambió.</summary>
public interface IBlogIndexer
{
    /// <param name="force">Vuelve a procesar todos los archivos aunque no hayan cambiado.</param>
    Task<BlogIndexReport> SyncAsync(bool force = false, CancellationToken cancellationToken = default);
}

/// <summary>Resultado de la última indexación (memoria del proceso), para el panel de administración.</summary>
public interface IBlogIndexStatus
{
    BlogIndexReport? Last { get; }

    /// <summary>Sube con cada indexación que cambió algo: sirve de clave para las cachés derivadas (sitemap).</summary>
    long Version { get; }

    void Record(BlogIndexReport report);
}

public sealed class BlogIndexStatus : IBlogIndexStatus
{
    private BlogIndexReport? _last;
    private long _version;

    public BlogIndexReport? Last => Volatile.Read(ref _last);
    public long Version => Interlocked.Read(ref _version);

    public void Record(BlogIndexReport report)
    {
        Volatile.Write(ref _last, report);
        if (report.HasChanges)
        {
            Interlocked.Increment(ref _version);
        }
    }
}

/// <summary>
/// Valores dinámicos que un artículo puede usar como marcadores <c>{{clave}}</c>; por ejemplo
/// <c>{{plan.basico.precio}}</c> se reemplaza por el precio vigente. Los valores forman parte de la huella del
/// archivo: si cambia un precio, la siguiente revisión periódica vuelve a renderizar los artículos.
/// </summary>
public interface IBlogTokenProvider
{
    Task<IReadOnlyDictionary<string, string>> GetTokensAsync(CancellationToken cancellationToken = default);
}
