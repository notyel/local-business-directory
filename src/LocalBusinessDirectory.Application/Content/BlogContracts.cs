using LocalBusinessDirectory.Application.Common.Validation;
using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;

namespace LocalBusinessDirectory.Application.Content;

/// <summary>Configuración del blog (sección <c>Blog</c> de appsettings).</summary>
public sealed class BlogOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Blog";

    /// <summary>Carpeta del contenido, relativa a la raíz de la aplicación: <c>posts/{año}/MM-DD-slug.md</c> y <c>authors/{slug}.md</c>.</summary>
    [NotEmptyOrWhitespace]
    public string ContentPath { get; set; } = "Content/Blog";

    /// <summary>Muestra los artículos programados (fecha futura) con su aviso; solo para revisarlos en desarrollo.</summary>
    public bool ShowScheduled { get; set; }

    /// <summary>Indexa al arrancar la aplicación (solo los archivos que cambiaron).</summary>
    public bool IndexOnStartup { get; set; } = true;

    /// <summary>Vuelve a indexar cuando cambia un archivo, sin reiniciar (sondeo: el hosting compartido no siempre notifica).</summary>
    public bool WatchForChanges { get; set; } = true;

    /// <summary>Revisión periódica de respaldo: detecta archivos nuevos y cambios en los valores de los marcadores (precios).</summary>
    [Range(1, 1440)]
    public int RescanMinutes { get; set; } = 15;

    /// <summary>Elementos por página.</summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 12;

    /// <summary>Firma de los artículos sin <c>author</c> en el front matter.</summary>
    [NotEmptyOrWhitespace]
    public string DefaultAuthor { get; set; } = "Equipo Nayuba";
}

/// <summary>Direcciones públicas del blog.</summary>
public static class BlogPaths
{
    /// <summary>Inicio.</summary>
    public const string Home = "/blog";

    /// <summary>URL canónica: sin ceros a la izquierda (<c>/blog/2026/8/4/slug</c>), igual en enlaces y sitemap.</summary>
    /// <param name="date">Fecha.</param>
    /// <param name="slug">Slug.</param>
    /// <returns>El texto resultante.</returns>
    public static string Post(DateOnly date, string slug) => $"/blog/{date.Year}/{date.Month}/{date.Day}/{slug}";

    /// <summary>Dirección de una categoría.</summary>
    /// <param name="slug">Slug.</param>
    /// <returns>El texto resultante.</returns>
    public static string Category(string slug) => $"/blog/categoria/{slug}";

    /// <summary>Dirección de una etiqueta.</summary>
    /// <param name="slug">Slug.</param>
    /// <returns>El texto resultante.</returns>
    public static string Tag(string slug) => $"/blog/etiqueta/{slug}";

    /// <summary>Dirección de un autor.</summary>
    /// <param name="slug">Slug.</param>
    /// <returns>El texto resultante.</returns>
    public static string Author(string slug) => $"/blog/autor/{slug}";
}

/// <summary>Resumen de un artículo para los listados.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Title">Título.</param>
/// <param name="Description">Descripción.</param>
/// <param name="PublishedOn">Fecha de publicación.</param>
/// <param name="UpdatedOn">Fecha de actualización.</param>
/// <param name="CategoryName">Nombre de la categoría.</param>
/// <param name="CategorySlug">Slug de la categoría.</param>
/// <param name="AuthorName">Nombre del autor.</param>
/// <param name="AuthorSlug">Slug del autor.</param>
/// <param name="ThumbnailImage">Imagen en miniatura.</param>
/// <param name="ImageAlt">Texto alternativo de la imagen.</param>
/// <param name="ReadingMinutes">Minutos de lectura.</param>
/// <param name="IsScheduled">Si está programado.</param>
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
    /// <summary>Dirección.</summary>
    public string Url => BlogPaths.Post(PublishedOn, Slug);

    /// <summary>Si se actualizó después de publicarse.</summary>
    public bool WasUpdated => UpdatedOn is { } updated && updated > PublishedOn;

    /// <summary>Última modificación (UTC).</summary>
    public DateOnly LastModified => WasUpdated ? UpdatedOn!.Value : PublishedOn;
}

/// <summary>Título de la tabla de contenido de un artículo.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Text">Texto.</param>
/// <param name="Level">Nivel del título.</param>
public sealed record BlogHeading(string Id, string Text, int Level);

/// <summary>Categoría o etiqueta del blog con su total de artículos.</summary>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Name">Nombre.</param>
/// <param name="PostCount">Total de artículos.</param>
public sealed record BlogTerm(string Slug, string Name, int PostCount = 0);

/// <summary>Enlace de un autor del blog.</summary>
/// <param name="Label">Etiqueta.</param>
/// <param name="Url">Dirección.</param>
public sealed record BlogAuthorLink(string Label, string Url);

/// <summary>Autor del blog para mostrar.</summary>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Name">Nombre.</param>
/// <param name="JobTitle">Cargo.</param>
/// <param name="Bio">Biografía.</param>
/// <param name="Image">Imagen.</param>
/// <param name="Links">Enlaces.</param>
public sealed record BlogAuthorDto(string Slug, string Name, string JobTitle, string Bio, string? Image, IReadOnlyList<BlogAuthorLink> Links)
{
    /// <summary>Dirección.</summary>
    public string Url => BlogPaths.Author(Slug);
}

/// <summary>Artículo completo para mostrar.</summary>
/// <param name="Summary">Resumen.</param>
/// <param name="Html">Contenido HTML.</param>
/// <param name="Markdown">Contenido en Markdown.</param>
/// <param name="HeroImage">Imagen principal.</param>
/// <param name="UpdateNote">Nota de la actualización.</param>
/// <param name="HideCta">Si se oculta la invitación final.</param>
/// <param name="HasCode">Si contiene bloques de código.</param>
/// <param name="WordCount">Cantidad de palabras.</param>
/// <param name="Toc">Tabla de contenido.</param>
/// <param name="Tags">Etiquetas.</param>
/// <param name="Author">Autor.</param>
/// <param name="Related">Relacionados.</param>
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
/// <param name="CategorySlug">Slug de la categoría.</param>
/// <param name="TagSlug">Slug de la etiqueta.</param>
/// <param name="AuthorSlug">Slug del autor.</param>
/// <param name="Text">Texto.</param>
public sealed record BlogQuery(string? CategorySlug = null, string? TagSlug = null, string? AuthorSlug = null, string? Text = null);

/// <summary>Resultado de una pasada de indexación del blog.</summary>
/// <param name="StartedAt">Momento de inicio (UTC).</param>
/// <param name="Duration">Duración.</param>
/// <param name="Added">Elementos nuevos.</param>
/// <param name="Updated">Elementos actualizados.</param>
/// <param name="Removed">Elementos eliminados.</param>
/// <param name="Unchanged">Elementos sin cambios.</param>
/// <param name="Authors">Autores.</param>
/// <param name="Errors">Errores.</param>
/// <param name="Skipped">Elementos omitidos, con su motivo.</param>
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
    /// <summary>Si hubo cambios.</summary>
    public bool HasChanges => Added + Updated + Removed > 0;
}

/// <summary>Totales del índice del blog.</summary>
/// <param name="Posts">Artículos.</param>
/// <param name="Published">Publicados.</param>
/// <param name="Scheduled">Programados.</param>
/// <param name="Categories">Categorías.</param>
/// <param name="Tags">Etiquetas.</param>
/// <param name="Authors">Autores.</param>
/// <param name="LastIndexedAt">Última indexación (UTC).</param>
public sealed record BlogIndexStats(int Posts, int Published, int Scheduled, int Categories, int Tags, int Authors, DateTime? LastIndexedAt);

/// <summary>Consultas del blog.</summary>
public interface IBlogRepository
{
    /// <param name="today">Día actual en Colombia: lo posterior está programado.</param>
    /// <param name="includeScheduled">Incluye los programados (desarrollo).</param>
    /// <param name="query">Consulta.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<BlogPostSummary>> ListAsync(BlogQuery query, DateOnly today, bool includeScheduled, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Respaldo de la búsqueda para errores de escritura: títulos parecidos (trigramas).</summary>
    /// <param name="text">Texto.</param>
    /// <param name="today">Fecha de hoy.</param>
    /// <param name="includeScheduled">Si se incluyen los artículos programados.</param>
    /// <param name="count">Cantidad.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BlogPostSummary>> ListSimilarTitlesAsync(string text, DateOnly today, bool includeScheduled, int count, CancellationToken cancellationToken = default);

    /// <summary>Busca un artículo por su slug.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="today">Fecha de hoy.</param>
    /// <param name="includeScheduled">Si se incluyen los artículos programados.</param>
    /// <param name="relatedCount">Cantidad de relacionados.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BlogPostDetail?> GetBySlugAsync(string slug, DateOnly today, bool includeScheduled, int relatedCount, CancellationToken cancellationToken = default);

    /// <summary>Busca una categoría.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BlogTerm?> GetCategoryAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Busca una etiqueta.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BlogTerm?> GetTagAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Busca un autor.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BlogAuthorDto?> GetAuthorAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Lista las categorías.</summary>
    /// <param name="today">Fecha de hoy.</param>
    /// <param name="includeScheduled">Si se incluyen los artículos programados.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BlogTerm>> ListCategoriesAsync(DateOnly today, bool includeScheduled, CancellationToken cancellationToken = default);

    /// <summary>Etiquetas más usadas.</summary>
    /// <param name="today">Fecha de hoy.</param>
    /// <param name="includeScheduled">Si se incluyen los artículos programados.</param>
    /// <param name="count">Cantidad.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BlogTerm>> ListTopTagsAsync(DateOnly today, bool includeScheduled, int count, CancellationToken cancellationToken = default);

    /// <summary>Artículos para el mapa del sitio.</summary>
    /// <param name="today">Fecha de hoy.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<(string Path, DateOnly LastModified)>> ListSitemapAsync(DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>Totales del blog.</summary>
    /// <param name="today">Fecha de hoy.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="BlogIndexStats"/>).</returns>
    Task<BlogIndexStats> GetStatsAsync(DateOnly today, CancellationToken cancellationToken = default);
}

/// <summary>Sincroniza los archivos Markdown con las tablas del blog. Solo procesa los archivos cuya huella cambió.</summary>
public interface IBlogIndexer
{
    /// <param name="force">Vuelve a procesar todos los archivos aunque no hayan cambiado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="BlogIndexReport"/>).</returns>
    Task<BlogIndexReport> SyncAsync(bool force = false, CancellationToken cancellationToken = default);
}

/// <summary>Resultado de la última indexación (memoria del proceso), para el panel de administración.</summary>
public interface IBlogIndexStatus
{
    /// <summary>Último resultado.</summary>
    BlogIndexReport? Last { get; }

    /// <summary>Sube con cada indexación que cambió algo: sirve de clave para las cachés derivadas (sitemap).</summary>
    long Version { get; }

    /// <summary>Guarda el resultado de una pasada.</summary>
    /// <param name="report">Reporte.</param>
    void Record(BlogIndexReport report);
}

/// <summary>Guarda en memoria el último resultado de la indexación del blog.</summary>
public sealed class BlogIndexStatus : IBlogIndexStatus
{
    private BlogIndexReport? _last;
    private long _version;

    /// <inheritdoc />
    public BlogIndexReport? Last => Volatile.Read(ref _last);

    /// <inheritdoc />
    public long Version => Interlocked.Read(ref _version);

    /// <inheritdoc />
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
    /// <summary>Marcadores y sus valores.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyDictionary<string, string>> GetTokensAsync(CancellationToken cancellationToken = default);
}
