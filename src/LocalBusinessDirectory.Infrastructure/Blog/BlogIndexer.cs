using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Content;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Content;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.Infrastructure.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Infrastructure.Blog;

/// <summary>
/// Lleva los archivos del blog a las tablas <c>blog_*</c>. A diferencia del motor de nakanaba-web —que vuelve a leer y
/// analizar todos los .md cada vez que expira su caché— aquí cada archivo se procesa una sola vez: se compara su huella
/// (SHA-256 del archivo + valores de los marcadores + versión del renderizador) con la guardada y solo se analizan los
/// nuevos o cambiados; los que desaparecieron se borran. Todo ocurre en una transacción con un bloqueo consultivo de
/// PostgreSQL, así varias instancias no indexan a la vez y los lectores nunca ven un índice a medias.
/// </summary>
/// <param name="db">Contexto de base de datos.</param>
/// <param name="processor">Dependencia <see cref="IBlogMarkdownProcessor"/>.</param>
/// <param name="tokenProviders">Dependencia <see cref="IEnumerable{T}"/>.</param>
/// <param name="options">Opciones.</param>
/// <param name="environment">Dependencia <see cref="IHostEnvironment"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="status">Dependencia <see cref="IBlogIndexStatus"/>.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class BlogIndexer(
    AppDbContext db,
    IBlogMarkdownProcessor processor,
    IEnumerable<IBlogTokenProvider> tokenProviders,
    IOptions<BlogOptions> options,
    IHostEnvironment environment,
    IClock clock,
    IBlogIndexStatus status,
    ILogger<BlogIndexer> logger) : IBlogIndexer
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));
    private readonly IBlogMarkdownProcessor _processor = processor ?? throw new ArgumentNullException(nameof(processor));
    private readonly IEnumerable<IBlogTokenProvider> _tokenProviders = tokenProviders ?? throw new ArgumentNullException(nameof(tokenProviders));
    private readonly IOptions<BlogOptions> _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly IHostEnvironment _environment = environment ?? throw new ArgumentNullException(nameof(environment));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly IBlogIndexStatus _status = status ?? throw new ArgumentNullException(nameof(status));
    private readonly ILogger<BlogIndexer> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>Clave del bloqueo consultivo (<c>pg_try_advisory_xact_lock</c>) que serializa las indexaciones.</summary>
    private const long AdvisoryLockKey = 0x426C6F67_496E6478; // "BlogIndx"

    /// <summary>Carpeta de las imágenes del blog.</summary>
    public string ContentRoot => Path.GetFullPath(Path.Combine(_environment.ContentRootPath, _options.Value.ContentPath));

    /// <inheritdoc />
    public async Task<BlogIndexReport> SyncAsync(bool force = false, CancellationToken cancellationToken = default)
    {
        var startedAt = _clock.UtcNow;
        var watch = Stopwatch.StartNew();
        var errors = new List<string>();

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var command = _db.Database.GetDbConnection().CreateCommand())
        {
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = $"SELECT pg_try_advisory_xact_lock({AdvisoryLockKey})";
            if (await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not true)
            {
                _logger.LogInformation(LogMessages.OtraInstanciaEstaIndexandoElBlogSeOmite);
                return new BlogIndexReport(startedAt, watch.Elapsed, 0, 0, 0, 0, 0, [], Skipped: true);
            }
        }

        var tokens = await GetTokensAsync(cancellationToken).ConfigureAwait(false);
        var authors = await SyncAuthorsAsync(force, errors, cancellationToken).ConfigureAwait(false);
        var (added, updated, removed, unchanged) = await SyncPostsAsync(tokens, force, errors, cancellationToken).ConfigureAwait(false);
        LinkAuthors(authors);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await RemoveOrphanTermsAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        var report = new BlogIndexReport(startedAt, watch.Elapsed, added, updated, removed, unchanged, authors.Count, errors);
        _status.Record(report);
        if (report.HasChanges || errors.Count > 0)
        {
            _logger.LogInformation(LogMessages.BlogIndexadoEnMsNuevosActualizadosEliminadosSin,
                (int)watch.Elapsed.TotalMilliseconds, added, updated, removed, unchanged, errors.Count);
        }

        foreach (var error in errors)
        {
            _logger.LogWarning("Blog: {Error}", error);
        }

        return report;
    }

    private async Task<(int Added, int Updated, int Removed, int Unchanged)> SyncPostsAsync(
        IReadOnlyDictionary<string, string> tokens, bool force, List<string> errors, CancellationToken cancellationToken)
    {
        var existing = await _db.BlogPosts.Include(p => p.Tags).ToDictionaryAsync(p => p.SourcePath, StringComparer.Ordinal, cancellationToken).ConfigureAwait(false);
        var slugOwners = existing.Values.ToDictionary(p => p.Slug, p => p.SourcePath, StringComparer.Ordinal);
        var categories = await _db.BlogCategories.ToDictionaryAsync(c => c.Slug, StringComparer.Ordinal, cancellationToken).ConfigureAwait(false);
        var tags = await _db.BlogTags.ToDictionaryAsync(t => t.Slug, StringComparer.Ordinal, cancellationToken).ConfigureAwait(false);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var places = new Dictionary<string, List<BlogPlaceRef>>(StringComparer.Ordinal);
        int added = 0, updated = 0, unchanged = 0;

        foreach (var (path, relative) in EnumerateFiles("posts"))
        {
            seen.Add(relative);
            var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            var content = Encoding.UTF8.GetString(bytes);
            var postPlaces = await GetPlacesAsync(BlogMarkdownProcessor.MunicipalityOf(content), places, cancellationToken).ConfigureAwait(false);
            var hash = Hash(bytes, Fingerprint(content, tokens, postPlaces));
            existing.TryGetValue(relative, out var post);
            if (post is not null && post.ContentHash == hash && !force)
            {
                unchanged++;
                continue;
            }

            ParsedBlogPost parsed;
            try
            {
                parsed = _processor.ParsePost(relative, content, tokens, postPlaces);
            }
            catch (BlogContentException ex)
            {
                // El archivo con errores conserva su versión anterior indexada (si la había) hasta que se corrija.
                errors.Add($"{relative}: {ex.Message}");
                continue;
            }

            if (slugOwners.TryGetValue(parsed.Slug, out var owner) && owner != relative)
            {
                errors.Add(ErrorMessages.Format(ErrorMessages.ElSlugYaLoUsa, relative, parsed.Slug, owner));
                continue;
            }

            if (post is null)
            {
                post = new BlogPost { SourcePath = relative };
                _db.BlogPosts.Add(post);
                existing[relative] = post;
                added++;
            }
            else
            {
                slugOwners.Remove(post.Slug);
                updated++;
            }

            slugOwners[parsed.Slug] = relative;
            Apply(post, parsed, hash, categories, tags);
        }

        var removed = 0;
        foreach (var (relative, post) in existing)
        {
            if (!seen.Contains(relative))
            {
                _db.BlogPosts.Remove(post);
                removed++;
            }
        }

        return (added, updated, removed, unchanged);
    }

    private void Apply(BlogPost post, ParsedBlogPost parsed, string hash, Dictionary<string, BlogCategory> categories, Dictionary<string, BlogTag> tags)
    {
        var category = parsed.Category is { } categoryName ? GetOrAdd(categories, categoryName, (slug, name) => _db.BlogCategories.Add(new BlogCategory { Slug = slug, Name = name }).Entity) : null;
        var postTags = parsed.Tags.Select(t => GetOrAdd(tags, t, (slug, name) => _db.BlogTags.Add(new BlogTag { Slug = slug, Name = name }).Entity)).DistinctBy(t => t.Id).ToList();

        post.Slug = parsed.Slug;
        post.ContentHash = hash;
        post.Title = parsed.Title;
        post.Description = parsed.Description;
        post.PublishedOn = parsed.PublishedOn;
        post.UpdatedOn = parsed.UpdatedOn;
        post.UpdateNote = parsed.UpdateNote;
        post.Category = category;
        post.CategoryId = category?.Id;
        post.AuthorName = parsed.Author ?? _options.Value.DefaultAuthor;
        post.HeroImage = parsed.HeroImage;
        post.ThumbnailImage = parsed.ThumbnailImage;
        post.ImageAlt = parsed.ImageAlt;
        post.HideCta = parsed.HideCta;
        post.Markdown = parsed.Markdown;
        post.Html = parsed.Html;
        post.PlainText = parsed.PlainText;
        post.SearchKeywords = string.Join(' ', new[] { parsed.Category }.Concat(parsed.Tags).Where(s => !string.IsNullOrEmpty(s)));
        post.TocJson = JsonSerializer.Serialize(parsed.Toc, BlogJson.Options);
        post.WordCount = parsed.WordCount;
        post.ReadingMinutes = parsed.ReadingMinutes;
        post.HasCode = parsed.HasCode;
        post.IndexedAt = _clock.UtcNow;

        var wanted = postTags.Select(t => t.Id).ToHashSet();
        post.Tags.RemoveAll(t => !wanted.Contains(t.TagId));
        foreach (var tag in postTags.Where(t => post.Tags.All(pt => pt.TagId != t.Id)))
        {
            post.Tags.Add(new BlogPostTag { PostId = post.Id, TagId = tag.Id });
        }
    }

    /// <summary>Busca el término por su slug (así "SEO local" y "seo local" son la misma etiqueta) o lo crea.</summary>
    private static T GetOrAdd<T>(Dictionary<string, T> terms, string name, Func<string, string, T> create)
    {
        var slug = TextUtils.Slugify(name, 100);
        if (!terms.TryGetValue(slug, out var term))
        {
            term = create(slug, name.Length > 100 ? name[..100] : name);
            terms[slug] = term;
        }

        return term;
    }

    private async Task<List<BlogAuthor>> SyncAuthorsAsync(bool force, List<string> errors, CancellationToken cancellationToken)
    {
        var existing = await _db.BlogAuthors.ToDictionaryAsync(a => a.Slug, StringComparer.Ordinal, cancellationToken).ConfigureAwait(false);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (path, relative) in EnumerateFiles("authors"))
        {
            var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            var hash = Hash(bytes, BlogMarkdownProcessor.RendererVersion);
            var slug = Path.GetFileNameWithoutExtension(relative).ToLowerInvariant();
            seen.Add(slug);
            if (existing.TryGetValue(slug, out var author) && author.ContentHash == hash && !force)
            {
                continue;
            }

            ParsedBlogAuthor parsed;
            try
            {
                parsed = _processor.ParseAuthor(relative, Encoding.UTF8.GetString(bytes));
            }
            catch (BlogContentException ex)
            {
                errors.Add($"{relative}: {ex.Message}");
                continue;
            }

            if (author is null)
            {
                author = _db.BlogAuthors.Add(new BlogAuthor { Slug = parsed.Slug }).Entity;
                existing[slug] = author;
            }

            author.Name = parsed.Name;
            author.JobTitle = parsed.JobTitle;
            author.Bio = parsed.Bio;
            author.Image = parsed.Image;
            author.LinksJson = JsonSerializer.Serialize(parsed.Links, BlogJson.Options);
            author.ContentHash = hash;
        }

        foreach (var (slug, author) in existing.Where(a => !seen.Contains(a.Key)).ToList())
        {
            _db.BlogAuthors.Remove(author);
            existing.Remove(slug);
        }

        return existing.Values.ToList();
    }

    /// <summary>
    /// Enlaza cada artículo con su autor por nombre o slug (<c>author: "Nombre"</c> o <c>author: slug</c>). Se hace en cada
    /// pasada porque un autor nuevo o renombrado no cambia la huella de sus artículos.
    /// </summary>
    private void LinkAuthors(List<BlogAuthor> authors)
    {
        var lookup = new Dictionary<string, BlogAuthor>(StringComparer.OrdinalIgnoreCase);
        foreach (var author in authors)
        {
            lookup.TryAdd(author.Slug, author);
            lookup.TryAdd(author.Name, author);
        }

        // SyncPostsAsync ya cargó todos los artículos: basta con los que sigue rastreando el contexto.
        var posts = _db.ChangeTracker.Entries<BlogPost>().Where(e => e.State != EntityState.Deleted).Select(e => e.Entity);
        foreach (var post in posts.ToList())
        {
            var author = lookup.GetValueOrDefault(post.AuthorName.Trim());
            if (post.AuthorId != author?.Id)
            {
                post.Author = author;
                post.AuthorId = author?.Id;
            }
        }
    }

    private async Task RemoveOrphanTermsAsync(CancellationToken cancellationToken)
    {
        await _db.BlogCategories.Where(c => !_db.BlogPosts.Any(p => p.CategoryId == c.Id)).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        await _db.BlogTags.Where(t => !_db.BlogPostTags.Any(pt => pt.TagId == t.Id)).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
    }

    private IEnumerable<(string Path, string Relative)> EnumerateFiles(string folder)
    {
        var root = Path.Combine(ContentRoot, folder);
        if (!Directory.Exists(root))
        {
            return [];
        }

        return Directory.EnumerateFiles(root, "*.md", SearchOption.AllDirectories)
            .Where(f => !Path.GetFileName(f).StartsWith('_')) // _borrador.md: no se publica
            .Select(f => (f, Path.GetRelativePath(ContentRoot, f).Replace('\\', '/')))
            .OrderBy(f => f.Item2, StringComparer.Ordinal);
    }

    private async Task<IReadOnlyDictionary<string, string>> GetTokensAsync(CancellationToken cancellationToken)
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in _tokenProviders)
        {
            foreach (var (key, value) in await provider.GetTokensAsync(cancellationToken).ConfigureAwait(false))
            {
                tokens[key] = value;
            }
        }

        return tokens;
    }

    /// <summary>Lugares publicados del municipio de un artículo, para enlazarlos (una consulta por municipio y pasada).</summary>
    private async Task<List<BlogPlaceRef>> GetPlacesAsync(string? municipality, Dictionary<string, List<BlogPlaceRef>> cache, CancellationToken cancellationToken)
    {
        if (municipality is null)
        {
            return [];
        }

        if (!cache.TryGetValue(municipality, out var places))
        {
            var rows = await _db.Businesses.AsNoTracking()
                .Where(b => b.Kind == ListingKind.Place && b.Status == BusinessStatus.Published && b.MunicipalityCode == municipality)
                .OrderBy(b => b.Slug)
                .Select(b => new { b.Name, b.Slug })
                .ToListAsync(cancellationToken).ConfigureAwait(false);
            places = rows.Select(b => new BlogPlaceRef(b.Name, Business.PublicPath(ListingKind.Place, b.Slug), municipality)).ToList();
            cache[municipality] = places;
        }

        return places;
    }

    /// <summary>
    /// Versión del renderizador + valores de los marcadores que el archivo usa: cambiar un precio solo vuelve a
    /// procesar los artículos que lo mencionan, y registrar o retirar un lugar, los artículos de su municipio.
    /// </summary>
    private static string Fingerprint(string content, IReadOnlyDictionary<string, string> tokens, List<BlogPlaceRef> places) =>
        BlogMarkdownProcessor.RendererVersion + "|" + string.Join("|", BlogMarkdownProcessor.UsedTokens(content)
            .Select(key => $"{key}={tokens.GetValueOrDefault(key)}").Concat(places.Select(p => $"{p.Name}={p.Url}")));

    private static string Hash(byte[] content, string fingerprint)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        sha.AppendData(content);
        sha.AppendData(Encoding.UTF8.GetBytes(fingerprint));
        return Convert.ToHexStringLower(sha.GetHashAndReset());
    }
}

internal static class BlogJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
