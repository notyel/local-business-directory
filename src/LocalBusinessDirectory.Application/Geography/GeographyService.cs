using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using Microsoft.Extensions.Caching.Memory;

namespace LocalBusinessDirectory.Application.Geography;

/// <summary>Departamento para mostrar.</summary>
/// <param name="Code">Código.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Latitude">Latitud.</param>
/// <param name="Longitude">Longitud.</param>
public sealed record DepartmentDto(string Code, string Name, string Slug, double Latitude, double Longitude);

/// <summary>Municipio para mostrar.</summary>
/// <param name="Code">Código.</param>
/// <param name="DepartmentCode">Código DIVIPOLA del departamento.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="DepartmentName">Nombre del departamento.</param>
/// <param name="DepartmentSlug">Slug del departamento.</param>
/// <param name="Latitude">Latitud.</param>
/// <param name="Longitude">Longitud.</param>
public sealed record MunicipalityDto(string Code, string DepartmentCode, string Name, string Slug, string DepartmentName, string DepartmentSlug, double Latitude, double Longitude)
{
    /// <summary>Nombre completo.</summary>
    public string FullName => $"{Name}, {DepartmentName}";
}

/// <summary>Consultas de geografía.</summary>
public interface IGeographyRepository
{
    /// <summary>Lista los departamentos.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>Lista los municipios.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<MunicipalityDto>> ListMunicipalitiesAsync(CancellationToken cancellationToken = default);

    /// <summary>Busca el municipio más cercano.</summary>
    /// <param name="latitude">Latitud.</param>
    /// <param name="longitude">Longitud.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<MunicipalityDto?> FindNearestMunicipalityAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}

/// <summary>Catálogo geográfico de Colombia.</summary>
public interface IGeographyService
{
    /// <summary>Lista los departamentos.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>Municipios de un departamento.</summary>
    /// <param name="departmentCode">Código DIVIPOLA del departamento.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<MunicipalityDto>> GetMunicipalitiesAsync(string departmentCode, CancellationToken cancellationToken = default);

    /// <summary>Busca un municipio por código.</summary>
    /// <param name="code">Código.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<MunicipalityDto?> GetMunicipalityAsync(string? code, CancellationToken cancellationToken = default);

    /// <summary>Busca un departamento por código.</summary>
    /// <param name="code">Código.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<DepartmentDto?> GetDepartmentAsync(string? code, CancellationToken cancellationToken = default);

    /// <summary>Busca un departamento por slug.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<DepartmentDto?> GetDepartmentBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Busca un municipio por slug.</summary>
    /// <param name="departmentCode">Código DIVIPOLA del departamento.</param>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<MunicipalityDto?> GetMunicipalityBySlugAsync(string departmentCode, string slug, CancellationToken cancellationToken = default);

    /// <summary>Busca el municipio más cercano.</summary>
    /// <param name="latitude">Latitud.</param>
    /// <param name="longitude">Longitud.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<MunicipalityDto?> FindNearestMunicipalityAsync(double latitude, double longitude, CancellationToken cancellationToken = default);

    /// <summary>Autocompletado de ciudades: coincidencia sin tildes, primero las que empiezan por el texto y las capitales.</summary>
    /// <param name="text">Texto.</param>
    /// <param name="take">Máximo de elementos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<MunicipalityDto>> SearchMunicipalitiesAsync(string? text, int take, CancellationToken cancellationToken = default);
}

/// <summary>Catálogo geográfico DIVIPOLA, en caché de memoria (datos estáticos).</summary>
/// <param name="repository">Dependencia <see cref="IGeographyRepository"/>.</param>
/// <param name="cache">Dependencia <see cref="IMemoryCache"/>.</param>
public sealed class GeographyService(IGeographyRepository repository, IMemoryCache cache) : IGeographyService
{
    private readonly IGeographyRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IMemoryCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));

    private const string DepartmentsKey = "geo:departments";
    private const string MunicipalitiesKey = "geo:municipalities";

    /// <inheritdoc />
    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default) =>
        (await _cache.GetOrCreateAsync(DepartmentsKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
            return await _repository.ListDepartmentsAsync(cancellationToken).ConfigureAwait(false);
        }).ConfigureAwait(false))!;

    /// <inheritdoc />
    public async Task<IReadOnlyList<MunicipalityDto>> GetMunicipalitiesAsync(string departmentCode, CancellationToken cancellationToken = default) =>
        (await AllMunicipalitiesAsync(cancellationToken).ConfigureAwait(false)).Where(m => m.DepartmentCode == departmentCode).ToList();

    /// <inheritdoc />
    public async Task<MunicipalityDto?> GetMunicipalityAsync(string? code, CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(code) ? null : (await AllMunicipalitiesAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(m => m.Code == code);

    /// <inheritdoc />
    public async Task<DepartmentDto?> GetDepartmentAsync(string? code, CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(code) ? null : (await GetDepartmentsAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(d => d.Code == code);

    /// <inheritdoc />
    public async Task<DepartmentDto?> GetDepartmentBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        (await GetDepartmentsAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(d => d.Slug == slug);

    /// <inheritdoc />
    public async Task<MunicipalityDto?> GetMunicipalityBySlugAsync(string departmentCode, string slug, CancellationToken cancellationToken = default) =>
        (await AllMunicipalitiesAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(m => m.DepartmentCode == departmentCode && m.Slug == slug);

    /// <inheritdoc />
    public Task<MunicipalityDto?> FindNearestMunicipalityAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
        GeoPoint.IsInColombia(latitude, longitude)
            ? _repository.FindNearestMunicipalityAsync(latitude, longitude, cancellationToken)
            : Task.FromResult<MunicipalityDto?>(null);

    /// <inheritdoc />
    public async Task<IReadOnlyList<MunicipalityDto>> SearchMunicipalitiesAsync(string? text, int take, CancellationToken cancellationToken = default)
    {
        var needle = TextUtils.NormalizeForComparison(text ?? string.Empty);
        if (needle.Length < 2)
        {
            return [];
        }

        return (await AllMunicipalitiesAsync(cancellationToken).ConfigureAwait(false))
            .Select(m => new { Municipality = m, Name = TextUtils.NormalizeForComparison(m.Name), Department = TextUtils.NormalizeForComparison(m.DepartmentName) })
            .Where(x => x.Name.Contains(needle, StringComparison.Ordinal) || $"{x.Name} {x.Department}".Contains(needle, StringComparison.Ordinal))
            .OrderByDescending(x => x.Name.StartsWith(needle, StringComparison.Ordinal))
            .ThenByDescending(x => x.Municipality.Code.EndsWith("001", StringComparison.Ordinal)) // capitales de departamento
            .ThenBy(x => x.Name.Length)
            .ThenBy(x => x.Name, StringComparer.Ordinal)
            .Take(Math.Clamp(take, 1, 20))
            .Select(x => x.Municipality)
            .ToList();
    }

    private async Task<IReadOnlyList<MunicipalityDto>> AllMunicipalitiesAsync(CancellationToken cancellationToken) =>
        (await _cache.GetOrCreateAsync(MunicipalitiesKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
            return await _repository.ListMunicipalitiesAsync(cancellationToken).ConfigureAwait(false);
        }).ConfigureAwait(false))!;
}
