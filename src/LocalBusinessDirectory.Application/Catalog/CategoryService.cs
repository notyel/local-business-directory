using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Common;
using Microsoft.Extensions.Caching.Memory;

namespace LocalBusinessDirectory.Application.Catalog;

/// <summary>Categoría para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="ParentId">Identificador de la categoría padre.</param>
/// <param name="Name">Nombre.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Description">Descripción.</param>
/// <param name="Icon">Icono.</param>
/// <param name="SortOrder">Posición en el orden.</param>
/// <param name="IsActive">Si está activo.</param>
public sealed record CategoryDto(int Id, int? ParentId, string Name, string Slug, string? Description, string Icon, int SortOrder, bool IsActive)
{
    /// <summary>Subcategorías.</summary>
    public IReadOnlyList<CategoryDto> Children { get; init; } = [];
}

/// <summary>Categoría con su total de negocios.</summary>
/// <param name="CategoryId">Identificador de la categoría.</param>
/// <param name="PublishedBusinesses">Negocios publicados.</param>
public sealed record CategoryCountDto(int CategoryId, int PublishedBusinesses);

/// <summary>Datos del formulario de categoría.</summary>
public sealed class CategoryInput
{
    /// <summary>Identificador de la categoría padre.</summary>
    public int? ParentId { get; set; }

    /// <summary>Nombre.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaElNombre))]
    [StringLength(80, MinimumLength = 2, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ElNombreDebeTenerEntre2Y80))]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Slug de la dirección pública.</summary>
    [StringLength(80)]
    [Display(Name = "Slug (opcional)")]
    public string? Slug { get; set; }

    /// <summary>Descripción.</summary>
    [StringLength(300)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    /// <summary>Icono.</summary>
    [Required]
    [StringLength(40)]
    [Display(Name = "Ícono")]
    public string Icon { get; set; } = "store";

    /// <summary>Posición en el orden.</summary>
    [Range(0, 1000)]
    [Display(Name = "Orden")]
    public int SortOrder { get; set; }

    /// <summary>Si está activo.</summary>
    [Display(Name = "Activa")]
    public bool IsActive { get; set; } = true;
}

/// <summary>Persistencia de categorías.</summary>
public interface ICategoryRepository : IRepository<Category>
{
    /// <summary>Lista todas las categorías.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<Category>> ListAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Category?> FindAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Indica si el slug existe.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Indica si el nombre existe en el mismo nivel.</summary>
    /// <param name="parentId">Identificador de la categoría padre.</param>
    /// <param name="name">Nombre.</param>
    /// <param name="excludeId">Identificador que se excluye.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> NameExistsAsync(int? parentId, string name, int? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Negocios publicados con esa categoría principal.</summary>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> CountPublishedWithPrimaryAsync(int categoryId, CancellationToken cancellationToken = default);

    /// <summary>Negocios publicados por categoría.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<CategoryCountDto>> CountPublishedByCategoryAsync(CancellationToken cancellationToken = default);
}

/// <summary>Consulta y gestión de categorías.</summary>
public interface ICategoryService
{
    /// <summary>Categorías activas en árbol.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<CategoryDto>> GetActiveTreeAsync(CancellationToken cancellationToken = default);

    /// <summary>Categorías activas en lista plana.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<CategoryDto>> GetActiveFlatAsync(CancellationToken cancellationToken = default);

    /// <summary>Busca una categoría activa por slug.</summary>
    /// <param name="slug">Slug.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<CategoryDto?> GetActiveBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Busca una categoría activa por identificador.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<CategoryDto?> GetActiveByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Identificadores de la categoría y sus subcategorías.</summary>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<int>> GetSelfAndDescendantIdsAsync(int categoryId, CancellationToken cancellationToken = default);

    /// <summary>Negocios publicados por categoría.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyDictionary<int, int>> GetPublishedCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>Todas las categorías, para administración.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<CategoryDto>> GetAllForAdminAsync(CancellationToken cancellationToken = default);

    /// <summary>Obtiene una categoría para editarla.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<CategoryInput?> GetForEditAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Crea una categoría.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>int</c>).</returns>
    Task<Result<int>> CreateAsync(Actor actor, CategoryInput input, CancellationToken cancellationToken = default);

    /// <summary>Actualiza una categoría.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UpdateAsync(Actor actor, int id, CategoryInput input, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="ICategoryService"/>.</summary>
/// <param name="repository">Dependencia <see cref="ICategoryRepository"/>.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="cache">Dependencia <see cref="IMemoryCache"/>.</param>
public sealed class CategoryService(
    ICategoryRepository repository,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IMemoryCache cache) : ICategoryService
{
    private readonly ICategoryRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IMemoryCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));

    private const string AllKey = "categories:all";
    private const string CountsKey = "categories:counts";

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoryDto>> GetActiveTreeAsync(CancellationToken cancellationToken = default) =>
        BuildTree((await AllAsync(cancellationToken).ConfigureAwait(false)).Where(c => c.IsActive).ToList());

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoryDto>> GetActiveFlatAsync(CancellationToken cancellationToken = default)
    {
        var all = await AllAsync(cancellationToken).ConfigureAwait(false);
        var active = all.Where(c => c.IsActive).ToList();
        var activeIds = active.Select(c => c.Id).ToHashSet();
        return active.Where(c => c.ParentId is null || activeIds.Contains(c.ParentId.Value)).ToList();
    }

    /// <inheritdoc />
    public async Task<CategoryDto?> GetActiveBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        (await GetActiveTreeAsync(cancellationToken).ConfigureAwait(false)).SelectMany(c => c.Children.Prepend(c)).FirstOrDefault(c => c.Slug == slug);

    /// <inheritdoc />
    public async Task<CategoryDto?> GetActiveByIdAsync(int id, CancellationToken cancellationToken = default) =>
        (await GetActiveFlatAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(c => c.Id == id);

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> GetSelfAndDescendantIdsAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var all = await AllAsync(cancellationToken).ConfigureAwait(false);
        return all.Where(c => c.Id == categoryId || c.ParentId == categoryId).Select(c => c.Id).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, int>> GetPublishedCountsAsync(CancellationToken cancellationToken = default) =>
        (await _cache.GetOrCreateAsync(CountsKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var counts = await _repository.CountPublishedByCategoryAsync(cancellationToken).ConfigureAwait(false);
            var all = await AllAsync(cancellationToken).ConfigureAwait(false);
            var result = counts.ToDictionary(c => c.CategoryId, c => c.PublishedBusinesses);
            // Las categorías padre acumulan los negocios de sus subcategorías.
            foreach (var parent in all.Where(c => c.ParentId is null))
            {
                var total = result.GetValueOrDefault(parent.Id) +
                            all.Where(c => c.ParentId == parent.Id).Sum(c => counts.FirstOrDefault(x => x.CategoryId == c.Id)?.PublishedBusinesses ?? 0);
                result[parent.Id] = total;
            }

            return (IReadOnlyDictionary<int, int>)result;
        }).ConfigureAwait(false))!;

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoryDto>> GetAllForAdminAsync(CancellationToken cancellationToken = default) =>
        BuildTree((await AllAsync(cancellationToken).ConfigureAwait(false)).ToList());

    /// <inheritdoc />
    public async Task<CategoryInput?> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _repository.FindAsync(id, cancellationToken).ConfigureAwait(false);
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

    /// <inheritdoc />
    public async Task<Result<int>> CreateAsync(Actor actor, CategoryInput input, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(null, input, cancellationToken).ConfigureAwait(false);
        if (!validation.Succeeded)
        {
            return Result<int>.From(validation);
        }

        var category = new Category();
        Apply(category, input);
        _repository.Add(category);
        _audit.Record(actor, "category.create", "Category", category.Slug, new { category.Name });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        InvalidateCache();
        return Result.Success(category.Id);
    }

    /// <inheritdoc />
    public async Task<Result> UpdateAsync(Actor actor, int id, CategoryInput input, CancellationToken cancellationToken = default)
    {
        var category = await _repository.FindAsync(id, cancellationToken).ConfigureAwait(false);
        if (category is null)
        {
            return Result.NotFound();
        }

        var validation = await ValidateAsync(category, input, cancellationToken).ConfigureAwait(false);
        if (!validation.Succeeded)
        {
            return validation;
        }

        if (category.IsActive && !input.IsActive)
        {
            var count = await _repository.CountPublishedWithPrimaryAsync(id, cancellationToken).ConfigureAwait(false);
            if (count > 0)
            {
                return Result.Invalid(ErrorMessages.Format(ErrorMessages.NoSePuedeDesactivarNegocioSPublicadosLa, count), nameof(CategoryInput.IsActive));
            }
        }

        Apply(category, input);
        _audit.Record(actor, "category.update", "Category", id, new { category.Name, category.IsActive });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        InvalidateCache();
        return Result.Success();
    }

    private async Task<Result> ValidateAsync(Category? existing, CategoryInput input, CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors();
        var name = input.Name?.Trim() ?? string.Empty;
        errors.AddIf(name.Length is < 2 or > 80, nameof(CategoryInput.Name), ErrorMessages.ElNombreDebeTenerEntre2Y80);
        var slug = TextUtils.Slugify(string.IsNullOrWhiteSpace(input.Slug) ? name : input.Slug);
        input.Slug = slug;

        if (input.ParentId is { } parentId)
        {
            var parent = await _repository.FindAsync(parentId, cancellationToken).ConfigureAwait(false);
            if (parent is null)
            {
                errors.Add(nameof(CategoryInput.ParentId), ErrorMessages.LaCategoriaPadreNoExiste);
            }
            else if (parent.ParentId is not null)
            {
                errors.Add(nameof(CategoryInput.ParentId), ErrorMessages.UnaSubcategoriaNoPuedeTenerSubcategorias);
            }
            else if (existing is not null && parent.Id == existing.Id)
            {
                errors.Add(nameof(CategoryInput.ParentId), ErrorMessages.UnaCategoriaNoPuedeSerSuPropioPadre);
            }

            if (existing is not null && (await _repository.ListAllAsync(cancellationToken).ConfigureAwait(false)).Any(c => c.ParentId == existing.Id))
            {
                errors.Add(nameof(CategoryInput.ParentId), ErrorMessages.EstaCategoriaTieneSubcategoriasNoPuedeConvertirseEn);
            }
        }

        if (!errors.HasErrors)
        {
            errors.AddIf(await _repository.SlugExistsAsync(slug, existing?.Id, cancellationToken).ConfigureAwait(false), nameof(CategoryInput.Slug), ErrorMessages.YaExisteUnaCategoriaConEsteSlug);
            errors.AddIf(await _repository.NameExistsAsync(input.ParentId, name, existing?.Id, cancellationToken).ConfigureAwait(false), nameof(CategoryInput.Name), ErrorMessages.YaExisteUnaCategoriaConEsteNombreEn);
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
        (await _cache.GetOrCreateAsync(AllKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            var list = await _repository.ListAllAsync(cancellationToken).ConfigureAwait(false);
            return (IReadOnlyList<CategoryDto>)list
                .Select(c => new CategoryDto(c.Id, c.ParentId, c.Name, c.Slug, c.Description, c.Icon, c.SortOrder, c.IsActive))
                .ToList();
        }).ConfigureAwait(false))!;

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
        _cache.Remove(AllKey);
        _cache.Remove(CountsKey);
    }
}
