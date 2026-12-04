using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace LocalBusinessDirectory.Infrastructure.Repositories;

/// <summary>Implementación de <see cref="IGeographyRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class GeographyRepository(AppDbContext db) : IGeographyRepository
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <inheritdoc />
    public async Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(CancellationToken cancellationToken = default) =>
        (await _db.Departments.AsNoTracking().OrderBy(d => d.Name)
            .Select(d => new { d.Code, d.Name, d.Slug, d.Location }).ToListAsync(cancellationToken).ConfigureAwait(false))
        .Select(d => new DepartmentDto(d.Code, d.Name, d.Slug, d.Location.Y, d.Location.X)).ToList();

    /// <inheritdoc />
    public async Task<IReadOnlyList<MunicipalityDto>> ListMunicipalitiesAsync(CancellationToken cancellationToken = default) =>
        (await _db.Municipalities.AsNoTracking().OrderBy(m => m.Name)
            .Select(m => new { m.Code, m.DepartmentCode, m.Name, m.Slug, DepartmentName = m.Department.Name, DepartmentSlug = m.Department.Slug, m.Location })
            .ToListAsync(cancellationToken).ConfigureAwait(false))
        .Select(m => new MunicipalityDto(m.Code, m.DepartmentCode, m.Name, m.Slug, m.DepartmentName, m.DepartmentSlug, m.Location.Y, m.Location.X)).ToList();

    /// <inheritdoc />
    public async Task<MunicipalityDto?> FindNearestMunicipalityAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        var point = GeoPoint.Create(latitude, longitude);
        var m = await _db.Municipalities.AsNoTracking()
            .OrderBy(x => x.Location.Distance(point))
            .Select(x => new { x.Code, x.DepartmentCode, x.Name, x.Slug, DepartmentName = x.Department.Name, DepartmentSlug = x.Department.Slug, x.Location })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        return m is null ? null : new MunicipalityDto(m.Code, m.DepartmentCode, m.Name, m.Slug, m.DepartmentName, m.DepartmentSlug, m.Location.Y, m.Location.X);
    }
}

/// <summary>Implementación de <see cref="ICategoryRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class CategoryRepository(AppDbContext db) : EfRepository<Category>(db), ICategoryRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Category>> ListAllAsync(CancellationToken cancellationToken = default) =>
        await Db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task<Category?> FindAsync(int id, CancellationToken cancellationToken = default) =>
        Db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken cancellationToken = default) =>
        Db.Categories.AnyAsync(c => c.Slug == slug && (excludeId == null || c.Id != excludeId), cancellationToken);

    /// <inheritdoc />
    public Task<bool> NameExistsAsync(int? parentId, string name, int? excludeId, CancellationToken cancellationToken = default) =>
        Db.Categories.AnyAsync(c => c.ParentId == parentId && c.Name.ToLower() == name.ToLower() && (excludeId == null || c.Id != excludeId), cancellationToken);

    /// <inheritdoc />
    public Task<int> CountPublishedWithPrimaryAsync(int categoryId, CancellationToken cancellationToken = default) =>
        Db.Businesses.CountAsync(b => b.PrimaryCategoryId == categoryId && b.Status == BusinessStatus.Published, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoryCountDto>> CountPublishedByCategoryAsync(CancellationToken cancellationToken = default)
    {
        var primary = Db.Businesses.Where(b => b.Status == BusinessStatus.Published).Select(b => new { b.Id, CategoryId = b.PrimaryCategoryId });
        var secondary = Db.BusinessCategories
            .Where(bc => Db.Businesses.Any(b => b.Id == bc.BusinessId && b.Status == BusinessStatus.Published))
            .Select(bc => new { Id = bc.BusinessId, bc.CategoryId });
        return await primary.Union(secondary)
            .GroupBy(x => x.CategoryId)
            .Select(g => new CategoryCountDto(g.Key, g.Count()))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Implementación de <see cref="IBusinessRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class BusinessRepository(AppDbContext db) : EfRepository<Business>(db), IBusinessRepository
{
    /// <inheritdoc />
    public Task<Business?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Businesses.Include(b => b.SecondaryCategories).FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Business?> FindWithScheduleAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Businesses.Include(b => b.Hours).Include(b => b.HourExceptions).AsSplitQuery().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Business?> FindWithServicesAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Businesses.Include(b => b.Services).ThenInclude(s => s.Images).Include(b => b.OfferingCategories).Include(b => b.SecondaryCategories).AsSplitQuery().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Business?> FindWithImagesAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Businesses.Include(b => b.Images).Include(b => b.Municipality).FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Business?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        Db.Businesses.FirstOrDefaultAsync(b => b.Slug == slug, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> SlugInUseAsync(string slug, Guid? excludeId, CancellationToken cancellationToken = default) =>
        await Db.Businesses.IgnoreQueryFilters().AnyAsync(b => b.Slug == slug && (excludeId == null || b.Id != excludeId), cancellationToken).ConfigureAwait(false) ||
        await Db.BusinessSlugHistory.AnyAsync(h => h.OldSlug == slug && (excludeId == null || h.BusinessId != excludeId), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public void AddSlugHistory(BusinessSlugHistory history)
    {
        // Si el negocio recupera un slug que ya tuvo, la entrada antigua deja de ser una redirección.
        Db.BusinessSlugHistory.Add(history);
    }

    /// <inheritdoc />
    public Task RemoveSlugHistoryAsync(string slug, Guid businessId, CancellationToken cancellationToken = default) =>
        Db.BusinessSlugHistory.Where(h => h.OldSlug == slug && h.BusinessId == businessId).ExecuteDeleteAsync(cancellationToken);

    /// <inheritdoc />
    public Task<string?> FindCurrentSlugByHistoryAsync(string oldSlug, CancellationToken cancellationToken = default) =>
        Db.BusinessSlugHistory.Where(h => h.OldSlug == oldSlug)
            .Join(Db.Businesses, h => h.BusinessId, b => b.Id, (h, b) => b.Slug)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasPossibleDuplicateAsync(string normalizedName, Point location, double meters, IReadOnlyCollection<string> phones, Guid? excludeId, CancellationToken cancellationToken = default) =>
        Db.Businesses.AnyAsync(b =>
            (excludeId == null || b.Id != excludeId) &&
            b.Status != BusinessStatus.Suspended &&
            ((b.NormalizedName == normalizedName && b.Location.IsWithinDistance(location, meters)) ||
             (b.Phone != null && phones.Contains(b.Phone)) ||
             (b.WhatsApp != null && phones.Contains(b.WhatsApp))), cancellationToken);

    /// <inheritdoc />
    public Task<int> CountCreatedByOwnerSinceAsync(Guid ownerId, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
        Db.Businesses.IgnoreQueryFilters().CountAsync(b => b.OwnerId == ownerId && b.CreatedAt >= sinceUtc, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OwnedBusinessRow>> ListOwnedAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
        await Db.Businesses.AsNoTracking().Where(b => b.OwnerId == ownerId)
            .OrderBy(b => b.Name)
            .Select(b => new OwnedBusinessRow(b.Id, b.Name, b.Slug, b.Status, b.StatusReason, b.Municipality.Name, b.PrimaryCategory.Name,
                b.RatingAverage, b.ReviewCount, b.IsVerified, b.LogoKey, b.CreatedAt))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetServiceNamesAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        await Db.BusinessServices.Where(s => s.BusinessId == businessId).Select(s => s.Name).ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task RecalculateRatingAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        BusinessStats.RecalculateRatingAsync(Db, businessId, cancellationToken);

    /// <inheritdoc />
    public Task<int> RecalculateFavoritesAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        BusinessStats.RecalculateFavoritesAsync(Db, businessId, cancellationToken);
}
