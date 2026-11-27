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

    private async Task<IReadOnlyList<MunicipalityDto>> AllMunicipalitiesAsync(CancellationToken cancellationToken) =>
        (await cache.GetOrCreateAsync(MunicipalitiesKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
            return await repository.ListMunicipalitiesAsync(cancellationToken);
        }))!;
}
