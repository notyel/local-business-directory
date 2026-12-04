using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Application.Seo;

/// <summary>Dirección de un mapa del sitio.</summary>
/// <param name="Path">Ruta.</param>
/// <param name="LastModified">Fecha de la última modificación en Colombia.</param>
/// <param name="Priority">Prioridad.</param>
public sealed record SitemapUrl(string Path, DateOnly? LastModified, decimal? Priority = null);

/// <summary>Ficha para el sitemap; <see cref="Promoted"/> = lugar de interés o negocio con el beneficio de visibilidad en buscadores.</summary>
/// <param name="Path">Ruta.</param>
/// <param name="UpdatedAt">Última actualización (UTC).</param>
/// <param name="Promoted">Si aparece destacado.</param>
public sealed record SitemapBusiness(string Path, DateTime UpdatedAt, bool Promoted);

/// <summary>Ubicación con negocios publicados.</summary>
/// <param name="DepartmentSlug">Slug del departamento.</param>
/// <param name="MunicipalitySlug">Slug del municipio.</param>
/// <param name="LastModified">Última modificación (UTC).</param>
public sealed record LocationWithBusinesses(string DepartmentSlug, string? MunicipalitySlug, DateTime LastModified);

/// <summary>Combinación de categoría y ubicación con negocios publicados.</summary>
/// <param name="DepartmentSlug">Slug del departamento.</param>
/// <param name="MunicipalitySlug">Slug del municipio.</param>
/// <param name="CategorySlug">Slug de la categoría.</param>
/// <param name="LastModified">Última modificación (UTC).</param>
public sealed record CategoryLocationWithBusinesses(string DepartmentSlug, string MunicipalitySlug, string CategorySlug, DateTime LastModified);

/// <summary>Consultas para los mapas del sitio.</summary>
public interface ISeoRepository
{
    /// <summary>Cuenta las fichas publicadas.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> CountPublishedAsync(CancellationToken cancellationToken = default);

    /// <summary>Página de fichas para el mapa del sitio.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<SitemapBusiness>> GetBusinessPageAsync(int page, int pageSize, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Ubicaciones con negocios.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<LocationWithBusinesses>> GetLocationsAsync(CancellationToken cancellationToken = default);

    /// <summary>Categorías con negocios.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<(string Slug, DateTime LastModified)>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary>Combinaciones de categoría y ubicación con negocios.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<CategoryLocationWithBusinesses>> GetCategoryLocationsAsync(CancellationToken cancellationToken = default);
}

/// <summary>Direcciones de los mapas del sitio.</summary>
public interface ISeoService
{
    /// <summary>Negocios por mapa del sitio.</summary>
    int BusinessesPerSitemap { get; }

    /// <summary>Cantidad de mapas del sitio de negocios.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> GetBusinessSitemapCountAsync(CancellationToken cancellationToken = default);

    /// <summary>Direcciones de un mapa de negocios.</summary>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<SitemapUrl>> GetBusinessUrlsAsync(int page, CancellationToken cancellationToken = default);

    /// <summary>Direcciones del directorio.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<SitemapUrl>> GetDirectoryUrlsAsync(CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="ISeoService"/>.</summary>
/// <param name="repository">Dependencia <see cref="ISeoRepository"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class SeoService(ISeoRepository repository, IClock clock) : ISeoService
{
    private readonly ISeoRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public int BusinessesPerSitemap => 10_000;

    /// <summary>Prioridad en el sitemap: las fichas con visibilidad en buscadores (planes de pago) van por delante de las gratuitas.</summary>
    public const decimal PromotedPriority = 0.9m;

    /// <summary>Prioridad estándar.</summary>
    public const decimal StandardPriority = 0.5m;

    /// <inheritdoc />
    public async Task<int> GetBusinessSitemapCountAsync(CancellationToken cancellationToken = default)
    {
        var count = await _repository.CountPublishedAsync(cancellationToken).ConfigureAwait(false);
        return Math.Max(1, (int)Math.Ceiling(count / (double)BusinessesPerSitemap));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SitemapUrl>> GetBusinessUrlsAsync(int page, CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            return [];
        }

        return (await _repository.GetBusinessPageAsync(page, BusinessesPerSitemap, _clock.UtcNow, cancellationToken).ConfigureAwait(false))
            .Select(b => new SitemapUrl(b.Path, ColombiaTime.DateOf(b.UpdatedAt), b.Promoted ? PromotedPriority : StandardPriority)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SitemapUrl>> GetDirectoryUrlsAsync(CancellationToken cancellationToken = default)
    {
        // Páginas fijas indexables (las de cuenta y la búsqueda llevan noindex y no van aquí).
        var urls = new List<SitemapUrl>
        {
            new("/", null), new("/categorias", null), new("/lugares", null), new("/directorio", null),
            new("/planes", null), new("/terminos", null), new("/privacidad", null)
        };
        urls.AddRange((await _repository.GetCategoriesAsync(cancellationToken).ConfigureAwait(false)).Select(c => new SitemapUrl($"/categorias/{c.Slug}", ColombiaTime.DateOf(c.LastModified))));
        urls.AddRange((await _repository.GetLocationsAsync(cancellationToken).ConfigureAwait(false)).Select(l =>
            new SitemapUrl(l.MunicipalitySlug is null ? $"/directorio/{l.DepartmentSlug}" : $"/directorio/{l.DepartmentSlug}/{l.MunicipalitySlug}", ColombiaTime.DateOf(l.LastModified))));
        urls.AddRange((await _repository.GetCategoryLocationsAsync(cancellationToken).ConfigureAwait(false)).Select(c =>
            new SitemapUrl($"/directorio/{c.DepartmentSlug}/{c.MunicipalitySlug}/{c.CategorySlug}", ColombiaTime.DateOf(c.LastModified))));
        return urls;
    }
}
