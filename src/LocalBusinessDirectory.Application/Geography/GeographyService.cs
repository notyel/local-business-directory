using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using Microsoft.Extensions.Caching.Memory;

namespace LocalBusinessDirectory.Application.Geography;

public sealed record DepartmentDto(string Code, string Name, string Slug, double Latitude, double Longitude);

public sealed record MunicipalityDto(string Code, string DepartmentCode, string Name, string Slug, string DepartmentName, string DepartmentSlug, double Latitude, double Longitude)
{
    public string FullName => $"{Name}, {DepartmentName}";
}

public interface IGeographyRepository
{
    Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MunicipalityDto>> ListMunicipalitiesAsync(CancellationToken cancellationToken = default);
    Task<MunicipalityDto?> FindNearestMunicipalityAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}

public interface IGeographyService
{
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MunicipalityDto>> GetMunicipalitiesAsync(string departmentCode, CancellationToken cancellationToken = default);
    Task<MunicipalityDto?> GetMunicipalityAsync(string? code, CancellationToken cancellationToken = default);
    Task<DepartmentDto?> GetDepartmentAsync(string? code, CancellationToken cancellationToken = default);
    Task<DepartmentDto?> GetDepartmentBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<MunicipalityDto?> GetMunicipalityBySlugAsync(string departmentCode, string slug, CancellationToken cancellationToken = default);
    Task<MunicipalityDto?> FindNearestMunicipalityAsync(double latitude, double longitude, CancellationToken cancellationToken = default);

    /// <summary>Autocompletado de ciudades: coincidencia sin tildes, primero las que empiezan por el texto y las capitales.</summary>
    Task<IReadOnlyList<MunicipalityDto>> SearchMunicipalitiesAsync(string? text, int take, CancellationToken cancellationToken = default);
}

/// <summary>Catálogo geográfico DIVIPOLA, en caché de memoria (datos estáticos).</summary>
public sealed class GeographyService(IGeographyRepository repository, IMemoryCache cache) : IGeographyService
{
    private const string DepartmentsKey = "geo:departments";
    private const string MunicipalitiesKey = "geo:municipalities";

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default) =>
        (await cache.GetOrCreateAsync(DepartmentsKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
            return await repository.ListDepartmentsAsync(cancellationToken);
        }))!;

    public async Task<IReadOnlyList<MunicipalityDto>> GetMunicipalitiesAsync(string departmentCode, CancellationToken cancellationToken = default) =>
        (await AllMunicipalitiesAsync(cancellationToken)).Where(m => m.DepartmentCode == departmentCode).ToList();

    public async Task<MunicipalityDto?> GetMunicipalityAsync(string? code, CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(code) ? null : (await AllMunicipalitiesAsync(cancellationToken)).FirstOrDefault(m => m.Code == code);

    public async Task<DepartmentDto?> GetDepartmentAsync(string? code, CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(code) ? null : (await GetDepartmentsAsync(cancellationToken)).FirstOrDefault(d => d.Code == code);

    public async Task<DepartmentDto?> GetDepartmentBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        (await GetDepartmentsAsync(cancellationToken)).FirstOrDefault(d => d.Slug == slug);

    public async Task<MunicipalityDto?> GetMunicipalityBySlugAsync(string departmentCode, string slug, CancellationToken cancellationToken = default) =>
        (await AllMunicipalitiesAsync(cancellationToken)).FirstOrDefault(m => m.DepartmentCode == departmentCode && m.Slug == slug);

    public Task<MunicipalityDto?> FindNearestMunicipalityAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
        GeoPoint.IsInColombia(latitude, longitude)
            ? repository.FindNearestMunicipalityAsync(latitude, longitude, cancellationToken)
            : Task.FromResult<MunicipalityDto?>(null);

    public async Task<IReadOnlyList<MunicipalityDto>> SearchMunicipalitiesAsync(string? text, int take, CancellationToken cancellationToken = default)
    {
        var needle = TextUtils.NormalizeForComparison(text ?? string.Empty);
        if (needle.Length < 2)
        {
            return [];
        }

        return (await AllMunicipalitiesAsync(cancellationToken))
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
        (await cache.GetOrCreateAsync(MunicipalitiesKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
            return await repository.ListMunicipalitiesAsync(cancellationToken);
        }))!;
}
