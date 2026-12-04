using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Application.Businesses;

// Categorías propias del menú de un negocio: crear, renombrar, ordenar, eliminar y asignar productos.
public sealed partial class BusinessService
{
    /// <inheritdoc />
    public async Task<Result> AddOfferingCategoryAsync(Actor actor, Guid businessId, string name, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var limits = await _planLimits.GetForBusinessAsync(business.Id, cancellationToken).ConfigureAwait(false);
        if (limits.MaxProductCategories <= 0)
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.TuPlanNoIncluyeCategoriasDeProductosMejora, limits.PlanName));
        }

        if (business.OfferingCategories.Count >= limits.MaxProductCategories)
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.TuPlanPermiteHastaCategorias, limits.PlanName, limits.MaxProductCategories));
        }

        var validation = ValidateCategoryName(business, name, null);
        if (!validation.Succeeded)
        {
            return validation;
        }

        business.OfferingCategories.Add(new OfferingCategory
        {
            BusinessId = business.Id,
            Name = CleanName(name),
            SortOrder = business.OfferingCategories.Count == 0 ? 0 : business.OfferingCategories.Max(c => c.SortOrder) + 1,
            CreatedAt = _clock.UtcNow
        });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> RenameOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, string name, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        var category = business?.OfferingCategories.FirstOrDefault(c => c.Id == categoryId);
        if (business is null || category is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var validation = ValidateCategoryName(business, name, categoryId);
        if (!validation.Succeeded)
        {
            return validation;
        }

        category.Name = CleanName(name);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> DeleteOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        var category = business?.OfferingCategories.FirstOrDefault(c => c.Id == categoryId);
        if (business is null || category is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        foreach (var service in business.Services.Where(s => s.CategoryId == categoryId))
        {
            service.CategoryId = null;
        }

        business.OfferingCategories.Remove(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> MoveOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, int direction, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var ordered = business.OfferingCategories.OrderBy(c => c.SortOrder).ThenBy(c => c.CreatedAt).ToList();
        var index = ordered.FindIndex(c => c.Id == categoryId);
        if (index < 0)
        {
            return Result.NotFound();
        }

        var target = Math.Clamp(index + Math.Sign(direction), 0, ordered.Count - 1);
        if (target != index)
        {
            (ordered[index], ordered[target]) = (ordered[target], ordered[index]);
            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].SortOrder = i;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<int>> AssignOfferingsAsync(Actor actor, Guid businessId, IReadOnlyCollection<Guid> serviceIds, Guid? categoryId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result<int>.NotFound();
        }

        if (categoryId is not null && business.OfferingCategories.All(c => c.Id != categoryId))
        {
            return Result<int>.NotFound();
        }

        var limits = await _planLimits.GetForBusinessAsync(business.Id, cancellationToken).ConfigureAwait(false);
        if (limits.MaxProductCategories <= 0)
        {
            return Result<int>.Invalid(ErrorMessages.Format(ErrorMessages.TuPlanNoIncluyeCategoriasDeProductos, limits.PlanName));
        }

        var selected = business.Services.Where(s => serviceIds.Contains(s.Id)).ToList();
        if (selected.Count == 0)
        {
            return Result<int>.Invalid(ErrorMessages.SeleccionaAlMenosUnProductoOServicio);
        }

        foreach (var service in selected)
        {
            service.CategoryId = categoryId;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(selected.Count);
    }

    /// <inheritdoc />
    public async Task<Result<int>> CreateCategoriesFromDescriptionsAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result<int>.NotFound();
        }

        var limits = await _planLimits.GetForBusinessAsync(business.Id, cancellationToken).ConfigureAwait(false);
        if (limits.MaxProductCategories <= 0)
        {
            return Result<int>.Invalid(ErrorMessages.Format(ErrorMessages.TuPlanNoIncluyeCategoriasDeProductos, limits.PlanName));
        }

        if (business.OfferingCategories.Count > 0)
        {
            return Result<int>.Invalid(ErrorMessages.TuMenuYaTieneCategoriasAsignaLosProductos);
        }

        var groups = MenuGrouping.SuggestFromDescriptions(
                business.Services.OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
                    .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.PriceFrom, s.SortOrder)).ToList())
            .Take(limits.MaxProductCategories)
            .ToList();
        if (groups.Count == 0)
        {
            return Result<int>.Invalid(ErrorMessages.NoEncontramosGruposRepetidosEnLasDescripcionesDe);
        }

        var now = _clock.UtcNow;
        for (var i = 0; i < groups.Count; i++)
        {
            var category = new OfferingCategory { BusinessId = business.Id, Name = CleanName(groups[i]), SortOrder = i, CreatedAt = now };
            business.OfferingCategories.Add(category);
            foreach (var service in business.Services.Where(s => MenuGrouping.SameGroup(s.Description, groups[i])))
            {
                // La descripción solo repetía el nombre del grupo: pasa a ser la categoría y queda libre para describir el producto.
                service.CategoryId = category.Id;
                service.Description = null;
            }
        }

        _audit.Record(actor, "business.menu-categories-from-descriptions", "Business", business.Id, new { Count = groups.Count });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(groups.Count);
    }

    /// <summary>La categoría pedida si pertenece al negocio; si no, ninguna.</summary>
    private static Guid? OwnCategory(Business business, Guid? categoryId) =>
        categoryId is { } id && business.OfferingCategories.Any(c => c.Id == id) ? id : null;

    private static string CleanName(string? name) => MenuGrouping.Collapse(name ?? string.Empty);

    private static Result ValidateCategoryName(Business business, string? name, Guid? excludeId)
    {
        var clean = CleanName(name);
        if (clean.Length is < 2 or > OfferingCategory.NameMaxLength)
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.ElNombreDeLaCategoriaDebeTenerEntre, OfferingCategory.NameMaxLength), "Name");
        }

        var normalized = TextUtils.NormalizeForComparison(clean);
        return business.OfferingCategories.Any(c => c.Id != excludeId && TextUtils.NormalizeForComparison(c.Name) == normalized)
            ? Result.Invalid(ErrorMessages.Format(ErrorMessages.YaTienesUnaCategoriaLlamada, clean), "Name")
            : Result.Success();
    }
}

/// <summary>Reglas para agrupar el catálogo de un negocio en secciones de menú.</summary>
public static class MenuGrouping
{
    /// <summary>Productos que se muestran en la ficha antes de enviar al menú completo.</summary>
    public const int PreviewCount = 6;

    private const int MaxGroupLength = 40;

    /// <summary>
    /// Descripciones cortas repetidas en dos o más productos ("Combos", "Snacks"): el dueño las usó como categoría.
    /// Se devuelven en el orden en que aparecen en el catálogo; hacen falta al menos dos grupos para sugerirlas.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <returns>Los elementos encontrados.</returns>
    public static IReadOnlyList<string> SuggestFromDescriptions(IReadOnlyList<ServiceDto> services)
    {
        var groups = services
            .Where(s => !string.IsNullOrWhiteSpace(s.Description) && s.Description.Trim().Length <= MaxGroupLength)
            .GroupBy(s => TextUtils.NormalizeForComparison(s.Description!))
            .Where(g => g.Count() >= 2)
            .Select(g => MenuGrouping.Collapse(g.First().Description!))
            .ToList();
        return groups.Count >= 2 ? groups : [];
    }

    /// <summary>Recorta y deja un solo espacio entre palabras.</summary>
    /// <param name="value">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string Collapse(string value) => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Indica si dos textos son del mismo grupo.</summary>
    /// <param name="description">Descripción.</param>
    /// <param name="group">Grupo.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool SameGroup(string? description, string group) =>
        !string.IsNullOrWhiteSpace(description) && TextUtils.NormalizeForComparison(description) == TextUtils.NormalizeForComparison(group);

    /// <summary>
    /// Secciones del menú público en el orden de las categorías; los productos sin categoría van al final.
    /// Sin categorías (o si el plan no las incluye) todo queda en una sola sección.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="categories">Categorías.</param>
    /// <returns>Los elementos encontrados.</returns>
    public static IReadOnlyList<MenuSection> BuildSections(IReadOnlyList<ServiceDto> services, IReadOnlyList<(Guid Id, string Name)> categories)
    {
        var known = categories.Select(c => c.Id).ToHashSet();
        var sections = categories
            .Select(c => new MenuSection(c.Id, c.Name, "cat-" + TextUtils.Slugify(c.Name, 40), services.Where(s => s.CategoryId == c.Id).ToList()))
            .Where(s => s.Items.Count > 0)
            .ToList();
        var loose = services.Where(s => s.CategoryId is not { } id || !known.Contains(id)).ToList();
        if (loose.Count > 0)
        {
            sections.Add(new MenuSection(null, sections.Count == 0 ? "Productos y servicios" : "Otros", "cat-otros", loose));
        }

        // Anclas únicas aunque dos nombres den el mismo slug.
        var seen = new HashSet<string>();
        return sections.Select(s =>
        {
            var anchor = s.Anchor;
            for (var n = 2; !seen.Add(anchor); n++)
            {
                anchor = $"{s.Anchor}-{n}";
            }

            return s with { Anchor = anchor };
        }).ToList();
    }
}
