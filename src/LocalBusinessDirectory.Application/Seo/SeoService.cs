namespace LocalBusinessDirectory.Application.Seo;

public sealed record SitemapUrl(string Path, DateTime? LastModified);

public sealed record LocationWithBusinesses(string DepartmentSlug, string? MunicipalitySlug, DateTime LastModified);

public sealed record CategoryLocationWithBusinesses(string DepartmentSlug, string MunicipalitySlug, string CategorySlug, DateTime LastModified);

public interface ISeoRepository
{
    Task<int> CountPublishedAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(string Path, DateTime UpdatedAt)>> GetBusinessPageAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LocationWithBusinesses>> GetLocationsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(string Slug, DateTime LastModified)>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryLocationWithBusinesses>> GetCategoryLocationsAsync(CancellationToken cancellationToken = default);
}

public interface ISeoService
{
    int BusinessesPerSitemap { get; }
    Task<int> GetBusinessSitemapCountAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SitemapUrl>> GetBusinessUrlsAsync(int page, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SitemapUrl>> GetDirectoryUrlsAsync(CancellationToken cancellationToken = default);
}

public sealed class SeoService(ISeoRepository repository) : ISeoService
{
    public int BusinessesPerSitemap => 10_000;

    public async Task<int> GetBusinessSitemapCountAsync(CancellationToken cancellationToken = default)
    {
        var count = await repository.CountPublishedAsync(cancellationToken);
        return Math.Max(1, (int)Math.Ceiling(count / (double)BusinessesPerSitemap));
    }

    public async Task<IReadOnlyList<SitemapUrl>> GetBusinessUrlsAsync(int page, CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            return [];
        }

        return (await repository.GetBusinessPageAsync(page, BusinessesPerSitemap, cancellationToken))
            .Select(b => new SitemapUrl(b.Path, b.UpdatedAt)).ToList();
    }

    public async Task<IReadOnlyList<SitemapUrl>> GetDirectoryUrlsAsync(CancellationToken cancellationToken = default)
    {
        // Páginas fijas indexables (las de cuenta y la búsqueda llevan noindex y no van aquí).
        var urls = new List<SitemapUrl>
        {
            new("/", null), new("/categorias", null), new("/lugares", null), new("/directorio", null),
            new("/planes", null), new("/terminos", null), new("/privacidad", null)
        };
        urls.AddRange((await repository.GetCategoriesAsync(cancellationToken)).Select(c => new SitemapUrl($"/categorias/{c.Slug}", c.LastModified)));
        urls.AddRange((await repository.GetLocationsAsync(cancellationToken)).Select(l =>
            new SitemapUrl(l.MunicipalitySlug is null ? $"/directorio/{l.DepartmentSlug}" : $"/directorio/{l.DepartmentSlug}/{l.MunicipalitySlug}", l.LastModified)));
        urls.AddRange((await repository.GetCategoryLocationsAsync(cancellationToken)).Select(c =>
            new SitemapUrl($"/directorio/{c.DepartmentSlug}/{c.MunicipalitySlug}/{c.CategorySlug}", c.LastModified)));
        return urls;
    }
}
