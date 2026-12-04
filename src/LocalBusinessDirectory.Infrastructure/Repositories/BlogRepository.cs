using System.Linq.Expressions;
using System.Text.Json;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Content;
using LocalBusinessDirectory.Domain.Content;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;

namespace LocalBusinessDirectory.Infrastructure.Repositories;

/// <summary>
/// Consultas del blog sobre las tablas indexadas. La búsqueda usa la columna <c>search_vector</c> (tsvector generado,
/// índice GIN) con <c>websearch_to_tsquery</c>: admite frases entre comillas, <c>-excluir</c> y <c>o</c>.
/// </summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class BlogRepository(AppDbContext db) : IBlogRepository
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    private const string TextSearchConfig = "spanish";

    /// <summary>Umbral de <c>word_similarity</c> para sugerir títulos cuando la búsqueda no encuentra nada.</summary>
    private const double SimilarityThreshold = 0.35;

    /// <inheritdoc />
    public async Task<PagedResult<BlogPostSummary>> ListAsync(BlogQuery query, DateOnly today, bool includeScheduled, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var posts = Visible(today, includeScheduled);
        if (query.CategorySlug is { } category)
        {
            posts = posts.Where(p => p.Category!.Slug == category);
        }

        if (query.TagSlug is { } tag)
        {
            posts = posts.Where(p => p.Tags.Any(t => t.Tag!.Slug == tag));
        }

        if (query.AuthorSlug is { } author)
        {
            posts = posts.Where(p => p.Author!.Slug == author);
        }

        IOrderedQueryable<BlogPost> ordered;
        if (query.Text is { Length: > 0 } text)
        {
            // La consulta va dentro de cada lambda para que se traduzca a SQL (como variable se evaluaría en memoria).
            posts = posts.Where(p => EF.Property<NpgsqlTsVector>(p, BlogPostConfiguration.SearchVectorProperty)
                .Matches(EF.Functions.WebSearchToTsQuery(TextSearchConfig, PgFunctions.Unaccent(text))));
            ordered = posts
                .OrderByDescending(p => EF.Property<NpgsqlTsVector>(p, BlogPostConfiguration.SearchVectorProperty)
                    .Rank(EF.Functions.WebSearchToTsQuery(TextSearchConfig, PgFunctions.Unaccent(text))))
                .ThenByDescending(p => p.PublishedOn);
        }
        else
        {
            ordered = posts.OrderByDescending(p => p.PublishedOn).ThenBy(p => p.Title);
        }

        var total = await posts.CountAsync(cancellationToken).ConfigureAwait(false);
        var items = total == 0
            ? []
            : await ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(Summary(today)).ToListAsync(cancellationToken).ConfigureAwait(false);
        return new PagedResult<BlogPostSummary>(items, page, pageSize, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BlogPostSummary>> ListSimilarTitlesAsync(string text, DateOnly today, bool includeScheduled, int count, CancellationToken cancellationToken = default)
    {
        var term = text.ToLowerInvariant();
        return await Visible(today, includeScheduled)
            .Select(p => new { Post = p, Score = EF.Functions.TrigramsWordSimilarity(PgFunctions.Unaccent(term), PgFunctions.Unaccent(p.Title.ToLower())) })
            .Where(x => x.Score >= SimilarityThreshold)
            .OrderByDescending(x => x.Score).ThenByDescending(x => x.Post.PublishedOn)
            .Take(count)
            .Select(x => x.Post)
            .Select(Summary(today))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<BlogPostDetail?> GetBySlugAsync(string slug, DateOnly today, bool includeScheduled, int relatedCount, CancellationToken cancellationToken = default)
    {
        var row = await Visible(today, includeScheduled)
            .Where(p => p.Slug == slug)
            .Select(p => new
            {
                Summary = new BlogPostSummary(p.Id, p.Slug, p.Title, p.Description, p.PublishedOn, p.UpdatedOn,
                    p.Category != null ? p.Category.Name : null, p.Category != null ? p.Category.Slug : null,
                    p.Author != null ? p.Author.Name : p.AuthorName, p.Author != null ? p.Author.Slug : null,
                    p.ThumbnailImage, p.ImageAlt, p.ReadingMinutes, p.PublishedOn > today),
                p.Html, p.Markdown, p.HeroImage, p.UpdateNote, p.HideCta, p.HasCode, p.WordCount, p.TocJson, p.CategoryId,
                Tags = p.Tags.OrderBy(t => t.Tag!.Name).Select(t => new BlogTerm(t.Tag!.Slug, t.Tag.Name, 0)).ToList(),
                Author = p.Author == null ? null : new { p.Author.Slug, p.Author.Name, p.Author.JobTitle, p.Author.Bio, p.Author.Image, p.Author.LinksJson }
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (row is null)
        {
            return null;
        }

        var related = await GetRelatedAsync(row.Summary.Id, row.CategoryId, today, relatedCount, cancellationToken).ConfigureAwait(false);
        var author = row.Author is { } a
            ? new BlogAuthorDto(a.Slug, a.Name, a.JobTitle, a.Bio, a.Image, Deserialize<BlogAuthorLink>(a.LinksJson))
            : null;
        return new BlogPostDetail(row.Summary, row.Html, row.Markdown, row.HeroImage, row.UpdateNote, row.HideCta, row.HasCode, row.WordCount,
            Deserialize<BlogHeading>(row.TocJson), row.Tags, author, related);
    }

    /// <summary>
    /// Relacionados: más etiquetas en común primero (cada una vale 2), luego la misma categoría (1) y luego lo más
    /// reciente. Nunca incluye programados: un enlace a ellos daría 404 en producción.
    /// </summary>
    private async Task<IReadOnlyList<BlogPostSummary>> GetRelatedAsync(Guid postId, Guid? categoryId, DateOnly today, int count, CancellationToken cancellationToken)
    {
        var tagIds = _db.BlogPostTags.Where(t => t.PostId == postId).Select(t => t.TagId);
        return await Visible(today, includeScheduled: false)
            .Where(p => p.Id != postId)
            .OrderByDescending(p => p.Tags.Count(t => tagIds.Contains(t.TagId)) * 2 + (categoryId != null && p.CategoryId == categoryId ? 1 : 0))
            .ThenByDescending(p => p.PublishedOn)
            .Take(count)
            .Select(Summary(today))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<BlogTerm?> GetCategoryAsync(string slug, CancellationToken cancellationToken = default) =>
        _db.BlogCategories.Where(c => c.Slug == slug).Select(c => new BlogTerm(c.Slug, c.Name, 0)).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public Task<BlogTerm?> GetTagAsync(string slug, CancellationToken cancellationToken = default) =>
        _db.BlogTags.Where(t => t.Slug == slug).Select(t => new BlogTerm(t.Slug, t.Name, 0)).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<BlogAuthorDto?> GetAuthorAsync(string slug, CancellationToken cancellationToken = default)
    {
        var author = await _db.BlogAuthors.AsNoTracking().FirstOrDefaultAsync(a => a.Slug == slug, cancellationToken).ConfigureAwait(false);
        return author is null ? null : new BlogAuthorDto(author.Slug, author.Name, author.JobTitle, author.Bio, author.Image, Deserialize<BlogAuthorLink>(author.LinksJson));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BlogTerm>> ListCategoriesAsync(DateOnly today, bool includeScheduled, CancellationToken cancellationToken = default) =>
        (await Visible(today, includeScheduled)
            .Where(p => p.Category != null)
            .GroupBy(p => new { p.Category!.Slug, p.Category.Name })
            .Select(g => new { g.Key.Slug, g.Key.Name, Count = g.Count() })
            .OrderByDescending(t => t.Count).ThenBy(t => t.Name)
            .ToListAsync(cancellationToken).ConfigureAwait(false))
        .Select(t => new BlogTerm(t.Slug, t.Name, t.Count)).ToList();

    /// <inheritdoc />
    public async Task<IReadOnlyList<BlogTerm>> ListTopTagsAsync(DateOnly today, bool includeScheduled, int count, CancellationToken cancellationToken = default)
    {
        var visibleIds = Visible(today, includeScheduled).Select(p => p.Id);
        var rows = await _db.BlogPostTags
            .Where(t => visibleIds.Contains(t.PostId))
            .GroupBy(t => new { t.Tag!.Slug, t.Tag.Name })
            .Select(g => new { g.Key.Slug, g.Key.Name, Count = g.Count() })
            .OrderByDescending(t => t.Count).ThenBy(t => t.Name)
            .Take(count)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return rows.Select(t => new BlogTerm(t.Slug, t.Name, t.Count)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<(string Path, DateOnly LastModified)>> ListSitemapAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        var rows = await Visible(today, includeScheduled: false)
            .OrderByDescending(p => p.PublishedOn)
            .Select(p => new { p.Slug, p.PublishedOn, p.UpdatedOn })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return rows.Select(r => (BlogPaths.Post(r.PublishedOn, r.Slug), r.UpdatedOn is { } u && u > r.PublishedOn ? u : r.PublishedOn)).ToList();
    }

    /// <inheritdoc />
    public async Task<BlogIndexStats> GetStatsAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        var posts = await _db.BlogPosts.CountAsync(cancellationToken).ConfigureAwait(false);
        var published = await _db.BlogPosts.CountAsync(p => p.PublishedOn <= today, cancellationToken).ConfigureAwait(false);
        return new BlogIndexStats(
            posts,
            published,
            posts - published,
            await _db.BlogCategories.CountAsync(cancellationToken).ConfigureAwait(false),
            await _db.BlogTags.CountAsync(cancellationToken).ConfigureAwait(false),
            await _db.BlogAuthors.CountAsync(cancellationToken).ConfigureAwait(false),
            await _db.BlogPosts.MaxAsync(p => (DateTime?)p.IndexedAt, cancellationToken).ConfigureAwait(false));
    }

    private IQueryable<BlogPost> Visible(DateOnly today, bool includeScheduled) =>
        includeScheduled ? _db.BlogPosts.AsNoTracking() : _db.BlogPosts.AsNoTracking().Where(p => p.PublishedOn <= today);

    private static Expression<Func<BlogPost, BlogPostSummary>> Summary(DateOnly today) => p => new BlogPostSummary(
        p.Id, p.Slug, p.Title, p.Description, p.PublishedOn, p.UpdatedOn,
        p.Category != null ? p.Category.Name : null, p.Category != null ? p.Category.Slug : null,
        p.Author != null ? p.Author.Name : p.AuthorName, p.Author != null ? p.Author.Slug : null,
        p.ThumbnailImage, p.ImageAlt, p.ReadingMinutes, p.PublishedOn > today);

    private static IReadOnlyList<T> Deserialize<T>(string json) =>
        string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<T>>(json, BlogJsonOptions) ?? [];

    private static readonly JsonSerializerOptions BlogJsonOptions = new(JsonSerializerDefaults.Web);
}
