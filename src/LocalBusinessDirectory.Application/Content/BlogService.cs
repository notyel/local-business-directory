using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Monetization;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Content;

/// <summary>Datos de la portada del blog.</summary>
/// <param name="Posts">Artículos.</param>
/// <param name="Page">Número de página.</param>
/// <param name="Categories">Categorías.</param>
/// <param name="Tags">Etiquetas.</param>
public sealed record BlogHome(IReadOnlyList<BlogPostSummary> Posts, PagedResult<BlogPostSummary> Page, IReadOnlyList<BlogTerm> Categories, IReadOnlyList<BlogTerm> Tags);

/// <summary>Listado de artículos con su filtro.</summary>
/// <param name="Page">Número de página.</param>
/// <param name="Categories">Categorías.</param>
/// <param name="IsFuzzy">Si los resultados son aproximados.</param>
public sealed record BlogListing(PagedResult<BlogPostSummary> Page, IReadOnlyList<BlogTerm> Categories, bool IsFuzzy = false);

/// <summary>Lectura del blog.</summary>
public interface IBlogService
{
    /// <summary>Elementos por página.</summary>
    int PageSize { get; }

    /// <summary>Fecha de hoy.</summary>
    DateOnly Today { get; }

    /// <summary>Datos de la portada.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="BlogHome"/>).</returns>
    Task<BlogHome> GetHomeAsync(int page, CancellationToken cancellationToken = default);

    /// <summary>Lista los artículos.</summary>
    /// <param name="query">Consulta.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="BlogListing"/>).</returns>
    Task<BlogListing> ListAsync(BlogQuery query, int page, CancellationToken cancellationToken = default);

    /// <summary>Búsqueda de texto completo; si no hay coincidencias, sugiere títulos parecidos (errores de escritura).</summary>
    /// <param name="text">Texto.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="BlogListing"/>).</returns>
    Task<BlogListing> SearchAsync(string text, int page, CancellationToken cancellationToken = default);

    /// <summary>Artículo completo, o null si no existe o aún está programado (salvo <see cref="BlogOptions.ShowScheduled"/>).</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BlogPostDetail?> GetPostAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Artículos de una categoría.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BlogTerm?> GetCategoryAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Artículos de una etiqueta.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BlogTerm?> GetTagAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Artículos de un autor.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<BlogAuthorDto?> GetAuthorAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Artículos más recientes.</summary>
    /// <param name="count">Cantidad.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<BlogPostSummary>> GetLatestAsync(int count, CancellationToken cancellationToken = default);

    /// <summary>Artículos para el mapa del sitio.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<(string Path, DateOnly LastModified)>> GetSitemapAsync(CancellationToken cancellationToken = default);

    /// <summary>Totales del blog.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="BlogIndexStats"/>).</returns>
    Task<BlogIndexStats> GetStatsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Lectura del blog. Todo sale de las tablas que mantiene <see cref="IBlogIndexer"/>: el disco solo se lee al indexar.
/// Los artículos con fecha futura quedan programados y se publican solos ese día (hora de Colombia), sin reindexar.
/// </summary>
/// <param name="repository">Dependencia <see cref="IBlogRepository"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="options">Opciones.</param>
public sealed class BlogService(IBlogRepository repository, IClock clock, IOptions<BlogOptions> options) : IBlogService
{
    private readonly IBlogRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly IOptions<BlogOptions> _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <summary>Longitud máxima de la búsqueda.</summary>
    public const int MaxQueryLength = 120;
    private const int RelatedCount = 3;

    private BlogOptions Options => _options.Value;
    private bool IncludeScheduled => Options.ShowScheduled;

    /// <inheritdoc />
    public int PageSize => Math.Clamp(Options.PageSize, 1, 50);

    /// <inheritdoc />
    public DateOnly Today => DateOnly.FromDateTime(_clock.ColombiaNow());

    /// <inheritdoc />
    public async Task<BlogHome> GetHomeAsync(int page, CancellationToken cancellationToken = default)
    {
        var listing = await _repository.ListAsync(new BlogQuery(), Today, IncludeScheduled, Math.Max(1, page), PageSize, cancellationToken).ConfigureAwait(false);
        var categories = await _repository.ListCategoriesAsync(Today, IncludeScheduled, cancellationToken).ConfigureAwait(false);
        var tags = await _repository.ListTopTagsAsync(Today, IncludeScheduled, 12, cancellationToken).ConfigureAwait(false);
        return new BlogHome(listing.Items, listing, categories, tags);
    }

    /// <inheritdoc />
    public async Task<BlogListing> ListAsync(BlogQuery query, int page, CancellationToken cancellationToken = default)
    {
        var listing = await _repository.ListAsync(query with { Text = null }, Today, IncludeScheduled, Math.Max(1, page), PageSize, cancellationToken).ConfigureAwait(false);
        return new BlogListing(listing, await _repository.ListCategoriesAsync(Today, IncludeScheduled, cancellationToken).ConfigureAwait(false));
    }

    /// <inheritdoc />
    public async Task<BlogListing> SearchAsync(string text, int page, CancellationToken cancellationToken = default)
    {
        var categories = await _repository.ListCategoriesAsync(Today, IncludeScheduled, cancellationToken).ConfigureAwait(false);
        var normalized = Normalize(text);
        if (normalized is null)
        {
            return new BlogListing(PagedResult<BlogPostSummary>.Empty(1, PageSize), categories);
        }

        page = Math.Max(1, page);
        var result = await _repository.ListAsync(new BlogQuery(Text: normalized), Today, IncludeScheduled, page, PageSize, cancellationToken).ConfigureAwait(false);
        if (result.TotalCount > 0 || page > 1)
        {
            return new BlogListing(result, categories);
        }

        var similar = await _repository.ListSimilarTitlesAsync(normalized, Today, IncludeScheduled, PageSize, cancellationToken).ConfigureAwait(false);
        return new BlogListing(new PagedResult<BlogPostSummary>(similar, 1, PageSize, similar.Count), categories, IsFuzzy: similar.Count > 0);
    }

    /// <inheritdoc />
    public Task<BlogPostDetail?> GetPostAsync(string slug, CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(slug)
            ? Task.FromResult<BlogPostDetail?>(null)
            : _repository.GetBySlugAsync(slug.Trim().ToLowerInvariant(), Today, IncludeScheduled, RelatedCount, cancellationToken);

    /// <inheritdoc />
    public Task<BlogTerm?> GetCategoryAsync(string slug, CancellationToken cancellationToken = default) => _repository.GetCategoryAsync(slug.ToLowerInvariant(), cancellationToken);

    /// <inheritdoc />
    public Task<BlogTerm?> GetTagAsync(string slug, CancellationToken cancellationToken = default) => _repository.GetTagAsync(slug.ToLowerInvariant(), cancellationToken);

    /// <inheritdoc />
    public Task<BlogAuthorDto?> GetAuthorAsync(string slug, CancellationToken cancellationToken = default) => _repository.GetAuthorAsync(slug.ToLowerInvariant(), cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<BlogPostSummary>> GetLatestAsync(int count, CancellationToken cancellationToken = default) =>
        (await _repository.ListAsync(new BlogQuery(), Today, includeScheduled: false, 1, Math.Clamp(count, 1, 50), cancellationToken).ConfigureAwait(false)).Items;

    /// <inheritdoc />
    public Task<IReadOnlyList<(string Path, DateOnly LastModified)>> GetSitemapAsync(CancellationToken cancellationToken = default) =>
        _repository.ListSitemapAsync(Today, cancellationToken);

    /// <inheritdoc />
    public Task<BlogIndexStats> GetStatsAsync(CancellationToken cancellationToken = default) => _repository.GetStatsAsync(Today, cancellationToken);

    /// <summary>Recorta y limpia el texto de búsqueda; null si no queda nada que buscar.</summary>
    /// <param name="text">Texto.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    public static string? Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var trimmed = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return trimmed.Length > MaxQueryLength ? trimmed[..MaxQueryLength] : trimmed;
    }
}

/// <summary>
/// Marcadores con los planes vigentes: <c>{{plan.{código}.precio}}</c> (p. ej. <c>$ 35.900</c>), <c>{{plan.{código}.nombre}}</c>
/// y <c>{{planes.desde}}</c> (el plan pago más barato).
/// </summary>
/// <param name="plans">Dependencia <see cref="IPlanAdminService"/>.</param>
public sealed class PlanBlogTokenProvider(IPlanAdminService plans) : IBlogTokenProvider
{
    private readonly IPlanAdminService _plans = plans ?? throw new ArgumentNullException(nameof(plans));

    private static readonly System.Globalization.CultureInfo Co = System.Globalization.CultureInfo.GetCultureInfo("es-CO");

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> GetTokensAsync(CancellationToken cancellationToken = default)
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var active = (await _plans.ListPlansAsync(cancellationToken).ConfigureAwait(false)).Where(p => p.IsActive).ToList();
        foreach (var plan in active)
        {
            var code = plan.Code.Trim().ToLowerInvariant();
            tokens[$"plan.{code}.nombre"] = plan.Name;
            tokens[$"plan.{code}.precio"] = Price(plan.MonthlyPriceCop);
        }

        if (active.Where(p => p.MonthlyPriceCop > 0).MinBy(p => p.MonthlyPriceCop) is { } cheapest)
        {
            tokens["planes.desde"] = Price(cheapest.MonthlyPriceCop);
        }

        return tokens;
    }

    private static string Price(long cop) => "$ " + cop.ToString("N0", Co);
}
