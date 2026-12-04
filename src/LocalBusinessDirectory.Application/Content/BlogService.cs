using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Monetization;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Content;

public sealed record BlogHome(IReadOnlyList<BlogPostSummary> Posts, PagedResult<BlogPostSummary> Page, IReadOnlyList<BlogTerm> Categories, IReadOnlyList<BlogTerm> Tags);

public sealed record BlogListing(PagedResult<BlogPostSummary> Page, IReadOnlyList<BlogTerm> Categories, bool IsFuzzy = false);

public interface IBlogService
{
    int PageSize { get; }
    DateOnly Today { get; }
    Task<BlogHome> GetHomeAsync(int page, CancellationToken cancellationToken = default);
    Task<BlogListing> ListAsync(BlogQuery query, int page, CancellationToken cancellationToken = default);

    /// <summary>Búsqueda de texto completo; si no hay coincidencias, sugiere títulos parecidos (errores de escritura).</summary>
    Task<BlogListing> SearchAsync(string text, int page, CancellationToken cancellationToken = default);

    /// <summary>Artículo completo, o null si no existe o aún está programado (salvo <see cref="BlogOptions.ShowScheduled"/>).</summary>
    Task<BlogPostDetail?> GetPostAsync(string slug, CancellationToken cancellationToken = default);

    Task<BlogTerm?> GetCategoryAsync(string slug, CancellationToken cancellationToken = default);
    Task<BlogTerm?> GetTagAsync(string slug, CancellationToken cancellationToken = default);
    Task<BlogAuthorDto?> GetAuthorAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BlogPostSummary>> GetLatestAsync(int count, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(string Path, DateOnly LastModified)>> GetSitemapAsync(CancellationToken cancellationToken = default);
    Task<BlogIndexStats> GetStatsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Lectura del blog. Todo sale de las tablas que mantiene <see cref="IBlogIndexer"/>: el disco solo se lee al indexar.
/// Los artículos con fecha futura quedan programados y se publican solos ese día (hora de Colombia), sin reindexar.
/// </summary>
public sealed class BlogService(IBlogRepository repository, IClock clock, IOptions<BlogOptions> options) : IBlogService
{
    public const int MaxQueryLength = 120;
    private const int RelatedCount = 3;

    private BlogOptions Options => options.Value;
    private bool IncludeScheduled => Options.ShowScheduled;

    public int PageSize => Math.Clamp(Options.PageSize, 1, 50);

    public DateOnly Today => DateOnly.FromDateTime(clock.ColombiaNow());

    public async Task<BlogHome> GetHomeAsync(int page, CancellationToken cancellationToken = default)
    {
        var listing = await repository.ListAsync(new BlogQuery(), Today, IncludeScheduled, Math.Max(1, page), PageSize, cancellationToken);
        var categories = await repository.ListCategoriesAsync(Today, IncludeScheduled, cancellationToken);
        var tags = await repository.ListTopTagsAsync(Today, IncludeScheduled, 12, cancellationToken);
        return new BlogHome(listing.Items, listing, categories, tags);
    }

    public async Task<BlogListing> ListAsync(BlogQuery query, int page, CancellationToken cancellationToken = default)
    {
        var listing = await repository.ListAsync(query with { Text = null }, Today, IncludeScheduled, Math.Max(1, page), PageSize, cancellationToken);
        return new BlogListing(listing, await repository.ListCategoriesAsync(Today, IncludeScheduled, cancellationToken));
    }

    public async Task<BlogListing> SearchAsync(string text, int page, CancellationToken cancellationToken = default)
    {
        var categories = await repository.ListCategoriesAsync(Today, IncludeScheduled, cancellationToken);
        var normalized = Normalize(text);
        if (normalized is null)
        {
            return new BlogListing(PagedResult<BlogPostSummary>.Empty(1, PageSize), categories);
        }

        page = Math.Max(1, page);
        var result = await repository.ListAsync(new BlogQuery(Text: normalized), Today, IncludeScheduled, page, PageSize, cancellationToken);
        if (result.TotalCount > 0 || page > 1)
        {
            return new BlogListing(result, categories);
        }

        var similar = await repository.ListSimilarTitlesAsync(normalized, Today, IncludeScheduled, PageSize, cancellationToken);
        return new BlogListing(new PagedResult<BlogPostSummary>(similar, 1, PageSize, similar.Count), categories, IsFuzzy: similar.Count > 0);
    }

    public Task<BlogPostDetail?> GetPostAsync(string slug, CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(slug)
            ? Task.FromResult<BlogPostDetail?>(null)
            : repository.GetBySlugAsync(slug.Trim().ToLowerInvariant(), Today, IncludeScheduled, RelatedCount, cancellationToken);

    public Task<BlogTerm?> GetCategoryAsync(string slug, CancellationToken cancellationToken = default) => repository.GetCategoryAsync(slug.ToLowerInvariant(), cancellationToken);

    public Task<BlogTerm?> GetTagAsync(string slug, CancellationToken cancellationToken = default) => repository.GetTagAsync(slug.ToLowerInvariant(), cancellationToken);

    public Task<BlogAuthorDto?> GetAuthorAsync(string slug, CancellationToken cancellationToken = default) => repository.GetAuthorAsync(slug.ToLowerInvariant(), cancellationToken);

    public async Task<IReadOnlyList<BlogPostSummary>> GetLatestAsync(int count, CancellationToken cancellationToken = default) =>
        (await repository.ListAsync(new BlogQuery(), Today, includeScheduled: false, 1, Math.Clamp(count, 1, 50), cancellationToken)).Items;

    public Task<IReadOnlyList<(string Path, DateOnly LastModified)>> GetSitemapAsync(CancellationToken cancellationToken = default) =>
        repository.ListSitemapAsync(Today, cancellationToken);

    public Task<BlogIndexStats> GetStatsAsync(CancellationToken cancellationToken = default) => repository.GetStatsAsync(Today, cancellationToken);

    /// <summary>Recorta y limpia el texto de búsqueda; null si no queda nada que buscar.</summary>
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
public sealed class PlanBlogTokenProvider(IPlanAdminService plans) : IBlogTokenProvider
{
    private static readonly System.Globalization.CultureInfo Co = System.Globalization.CultureInfo.GetCultureInfo("es-CO");

    public async Task<IReadOnlyDictionary<string, string>> GetTokensAsync(CancellationToken cancellationToken = default)
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var active = (await plans.ListPlansAsync(cancellationToken)).Where(p => p.IsActive).ToList();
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
