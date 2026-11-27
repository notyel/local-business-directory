using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Common;
using Microsoft.Extensions.Caching.Memory;

namespace LocalBusinessDirectory.Application.Catalog;

public sealed record CategoryDto(int Id, int? ParentId, string Name, string Slug, string? Description, string Icon, int SortOrder, bool IsActive)
{
    public IReadOnlyList<CategoryDto> Children { get; init; } = [];
}

public sealed record CategoryCountDto(int CategoryId, int PublishedBusinesses);

public sealed class CategoryInput
{
    public int? ParentId { get; set; }

    [Required(ErrorMessage = "Ingresa el nombre.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 80 caracteres.")]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Slug (opcional)")]
    public string? Slug { get; set; }

    [StringLength(300)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Ícono")]
    public string Icon { get; set; } = "store";

    [Range(0, 1000)]
    [Display(Name = "Orden")]
    public int SortOrder { get; set; }

    [Display(Name = "Activa")]
    public bool IsActive { get; set; } = true;
}

public interface ICategoryRepository : IRepository<Category>
{
    Task<IReadOnlyList<Category>> ListAllAsync(CancellationToken cancellationToken = default);
    Task<Category?> FindAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(int? parentId, string name, int? excludeId, CancellationToken cancellationToken = default);
    Task<int> CountPublishedWithPrimaryAsync(int categoryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryCountDto>> CountPublishedByCategoryAsync(CancellationToken cancellationToken = default);
}

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetActiveTreeAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryDto>> GetActiveFlatAsync(CancellationToken cancellationToken = default);
    Task<CategoryDto?> GetActiveBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<CategoryDto?> GetActiveByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<int>> GetSelfAndDescendantIdsAsync(int categoryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<int, int>> GetPublishedCountsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryDto>> GetAllForAdminAsync(CancellationToken cancellationToken = default);
    Task<CategoryInput?> GetForEditAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<int>> CreateAsync(Actor actor, CategoryInput input, CancellationToken cancellationToken = default);
    Task<Result> UpdateAsync(Actor actor, int id, CategoryInput input, CancellationToken cancellationToken = default);
}

public sealed class CategoryService(
    ICategoryRepository repository,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IMemoryCache cache) : ICategoryService
{
    private const string AllKey = "categories:all";
    private const string CountsKey = "categories:counts";

    public async Task<IReadOnlyList<CategoryDto>> GetActiveTreeAsync(CancellationToken cancellationToken = default) =>
        BuildTree((await AllAsync(cancellationToken)).Where(c => c.IsActive).ToList());

    public async Task<IReadOnlyList<CategoryDto>> GetActiveFlatAsync(CancellationToken cancellationToken = default)
    {
        var all = await AllAsync(cancellationToken);
        var active = all.Where(c => c.IsActive).ToList();
        var activeIds = active.Select(c => c.Id).ToHashSet();
        return active.Where(c => c.ParentId is null || activeIds.Contains(c.ParentId.Value)).ToList();
    }

    public async Task<CategoryDto?> GetActiveBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        (await GetActiveTreeAsync(cancellationToken)).SelectMany(c => c.Children.Prepend(c)).FirstOrDefault(c => c.Slug == slug);

    public async Task<CategoryDto?> GetActiveByIdAsync(int id, CancellationToken cancellationToken = default) =>
        (await GetActiveFlatAsync(cancellationToken)).FirstOrDefault(c => c.Id == id);

    public async Task<IReadOnlyList<int>> GetSelfAndDescendantIdsAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var all = await AllAsync(cancellationToken);
        return all.Where(c => c.Id == categoryId || c.ParentId == categoryId).Select(c => c.Id).ToList();
    }

    public async Task<IReadOnlyDictionary<int, int>> GetPublishedCountsAsync(CancellationToken cancellationToken = default) =>
        (await cache.GetOrCreateAsync(CountsKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var counts = await repository.CountPublishedByCategoryAsync(cancellationToken);
            var all = await AllAsync(cancellationToken);
            var result = counts.ToDictionary(c => c.CategoryId, c => c.PublishedBusinesses);
            // Las categorías padre acumulan los negocios de sus subcategorías.
            foreach (var parent in all.Where(c => c.ParentId is null))
            {
                var total = result.GetValueOrDefault(parent.Id) +
                            all.Where(c => c.ParentId == parent.Id).Sum(c => counts.FirstOrDefault(x => x.CategoryId == c.Id)?.PublishedBusinesses ?? 0);
                result[parent.Id] = total;
            }

            return (IReadOnlyDictionary<int, int>)result;
        }))!;

    public async Task<IReadOnlyList<CategoryDto>> GetAllForAdminAsync(CancellationToken cancellationToken = default) =>
        BuildTree((await AllAsync(cancellationToken)).ToList());

    public async Task<CategoryInput?> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await repository.FindAsync(id, cancellationToken);
        return category is null
            ? null
            : new CategoryInput
            {
                ParentId = category.ParentId,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,
                Icon = category.Icon,
                SortOrder = category.SortOrder,
                IsActive = category.IsActive
            };
    }

    public async Task<Result<int>> CreateAsync(Actor actor, CategoryInput input, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(null, input, cancellationToken);
        if (!validation.Succeeded)
        {
            return Result<int>.From(validation);
        }

        var category = new Category();
        Apply(category, input);
        repository.Add(category);
        audit.Record(actor, "category.create", "Category", category.Slug, new { category.Name });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        InvalidateCache();
        return Result.Success(category.Id);
    }

    public async Task<Result> UpdateAsync(Actor actor, int id, CategoryInput input, CancellationToken cancellationToken = default)
    {
        var category = await repository.FindAsync(id, cancellationToken);
        if (category is null)
        {
            return Result.NotFound();
        }

        var validation = await ValidateAsync(category, input, cancellationToken);
        if (!validation.Succeeded)
        {
            return validation;
        }

        if (category.IsActive && !input.IsActive)
        {
            var count = await repository.CountPublishedWithPrimaryAsync(id, cancellationToken);
            if (count > 0)
            {
                return Result.Invalid($"No se puede desactivar: {count} negocio(s) publicados la usan como categoría principal. Reasígnalos primero.", nameof(CategoryInput.IsActive));
            }
        }

        Apply(category, input);
        audit.Record(actor, "category.update", "Category", id, new { category.Name, category.IsActive });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        InvalidateCache();
        return Result.Success();
    }

    private async Task<Result> ValidateAsync(Category? existing, CategoryInput input, CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors();
        var name = input.Name?.Trim() ?? string.Empty;
        errors.AddIf(name.Length is < 2 or > 80, nameof(CategoryInput.Name), "El nombre debe tener entre 2 y 80 caracteres.");
        var slug = TextUtils.Slugify(string.IsNullOrWhiteSpace(input.Slug) ? name : input.Slug);
        input.Slug = slug;

        if (input.ParentId is { } parentId)
        {
            var parent = await repository.FindAsync(parentId, cancellationToken);
            if (parent is null)
            {
                errors.Add(nameof(CategoryInput.ParentId), "La categoría padre no existe.");
            }
            else if (parent.ParentId is not null)
            {
                errors.Add(nameof(CategoryInput.ParentId), "Una subcategoría no puede tener subcategorías.");
            }
            else if (existing is not null && parent.Id == existing.Id)
            {
                errors.Add(nameof(CategoryInput.ParentId), "Una categoría no puede ser su propio padre.");
            }

            if (existing is not null && (await repository.ListAllAsync(cancellationToken)).Any(c => c.ParentId == existing.Id))
            {
                errors.Add(nameof(CategoryInput.ParentId), "Esta categoría tiene subcategorías; no puede convertirse en subcategoría.");
            }
        }

        if (!errors.HasErrors)
        {
            errors.AddIf(await repository.SlugExistsAsync(slug, existing?.Id, cancellationToken), nameof(CategoryInput.Slug), "Ya existe una categoría con este slug.");
            errors.AddIf(await repository.NameExistsAsync(input.ParentId, name, existing?.Id, cancellationToken), nameof(CategoryInput.Name), "Ya existe una categoría con este nombre en el mismo nivel.");
        }

        return errors.ToResult();
    }

    private static void Apply(Category category, CategoryInput input)
    {
        category.ParentId = input.ParentId;
        category.Name = input.Name.Trim();
        category.Slug = input.Slug!;
        category.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        category.Icon = string.IsNullOrWhiteSpace(input.Icon) ? "store" : input.Icon.Trim();
        category.SortOrder = input.SortOrder;
        category.IsActive = input.IsActive;
    }

    private async Task<IReadOnlyList<CategoryDto>> AllAsync(CancellationToken cancellationToken) =>
        (await cache.GetOrCreateAsync(AllKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            var list = await repository.ListAllAsync(cancellationToken);
            return (IReadOnlyList<CategoryDto>)list
                .Select(c => new CategoryDto(c.Id, c.ParentId, c.Name, c.Slug, c.Description, c.Icon, c.SortOrder, c.IsActive))
                .ToList();
        }))!;

    private static IReadOnlyList<CategoryDto> BuildTree(IReadOnlyList<CategoryDto> flat) =>
        flat.Where(c => c.ParentId is null)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => c with
            {
                Children = flat.Where(x => x.ParentId == c.Id).OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToList()
            })
            .ToList();

    private void InvalidateCache()
    {
        cache.Remove(AllKey);
        cache.Remove(CountsKey);
    }
}
