using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Businesses;

public interface IBusinessService
{
    Task<Result<BusinessRegistrationResult>> RegisterAsync(Actor actor, BusinessInput input, CancellationToken cancellationToken = default);
    Task<Result<BusinessEditDto>> GetForEditAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
    Task<Result<string>> UpdateAsync(Actor actor, Guid businessId, BusinessInput input, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OwnedBusinessRow>> ListOwnedAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result> SetVisibilityAsync(Actor actor, Guid businessId, bool published, CancellationToken cancellationToken = default);

    Task<Result<ScheduleDto>> GetScheduleAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
    Task<Result> SaveWeeklyHoursAsync(Actor actor, Guid businessId, IReadOnlyList<HourIntervalInput> intervals, CancellationToken cancellationToken = default);
    Task<Result> AddExceptionAsync(Actor actor, Guid businessId, HourExceptionInput input, CancellationToken cancellationToken = default);
    Task<Result> RemoveExceptionAsync(Actor actor, Guid businessId, Guid exceptionId, CancellationToken cancellationToken = default);

    Task<Result<ServicesDto>> GetServicesAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
    Task<Result> AddServiceAsync(Actor actor, Guid businessId, ServiceInput input, CancellationToken cancellationToken = default);
    Task<Result> UpdateServiceAsync(Actor actor, Guid businessId, Guid serviceId, ServiceInput input, CancellationToken cancellationToken = default);
    Task<Result> DeleteServiceAsync(Actor actor, Guid businessId, Guid serviceId, CancellationToken cancellationToken = default);

    Task<Result> AddOfferingCategoryAsync(Actor actor, Guid businessId, string name, CancellationToken cancellationToken = default);
    Task<Result> RenameOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, string name, CancellationToken cancellationToken = default);
    Task<Result> DeleteOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, CancellationToken cancellationToken = default);
    Task<Result> MoveOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, int direction, CancellationToken cancellationToken = default);
    Task<Result<int>> AssignOfferingsAsync(Actor actor, Guid businessId, IReadOnlyCollection<Guid> serviceIds, Guid? categoryId, CancellationToken cancellationToken = default);
    Task<Result<int>> CreateCategoriesFromDescriptionsAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
}

public sealed partial class BusinessService(
    IBusinessRepository businesses,
    IUserRepository users,
    ICategoryService categories,
    IGeographyService geography,
    IPlanLimitService planLimits,
    IAuditService audit,
    IFileStorage storage,
    IUnitOfWork unitOfWork,
    IClock clock) : IBusinessService
{
    public const double DuplicateRadiusMeters = 150;
    public const double MaxDistanceFromMunicipalityKm = 60;
    public const int MaxRegistrationsPerDay = 10;

    public async Task<Result<BusinessRegistrationResult>> RegisterAsync(Actor actor, BusinessInput input, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(actor.UserId, cancellationToken);
        if (user is null || user.Status != UserStatus.Active)
        {
            return Result<BusinessRegistrationResult>.Forbidden();
        }

        if (!user.IsEmailVerified)
        {
            return Result<BusinessRegistrationResult>.Forbidden("Debes verificar tu correo antes de registrar un negocio.");
        }

        var isPlace = input.Kind == ListingKind.Place;
        if (isPlace && !actor.IsAdmin)
        {
            return Result<BusinessRegistrationResult>.Forbidden("Solo los administradores pueden registrar lugares de interés.");
        }

        var now = clock.UtcNow;
        if (!actor.IsAdmin && await businesses.CountCreatedByOwnerSinceAsync(actor.UserId, now.AddDays(-1), cancellationToken) >= MaxRegistrationsPerDay)
        {
            return Result<BusinessRegistrationResult>.Invalid($"Alcanzaste el límite de {MaxRegistrationsPerDay} negocios registrados en 24 horas.");
        }

        var validated = await ValidateAsync(input, input.Kind, cancellationToken);
        if (!validated.Succeeded)
        {
            return Result<BusinessRegistrationResult>.From(validated);
        }

        var data = validated.Value!;
        // Los lugares de interés no tienen propietario comercial: los gestionan los administradores.
        var business = new Business { Kind = input.Kind, OwnerId = isPlace ? null : actor.UserId };
        Apply(business, data);
        business.Slug = await GenerateUniqueSlugAsync(data.Name, data.Municipality.Name, null, cancellationToken);

        var phones = new[] { business.Phone, business.WhatsApp }.Where(p => p is not null).Cast<string>().ToList();
        var duplicate = await businesses.HasPossibleDuplicateAsync(business.NormalizedName, business.Location, DuplicateRadiusMeters, phones, null, cancellationToken);
        if (duplicate)
        {
            business.Status = BusinessStatus.UnderReview;
            business.StatusReason = "Posible duplicado de un negocio existente. Un administrador lo revisará.";
        }
        else
        {
            business.Publish(now);
        }

        business.SearchKeywords = BuildKeywords(data.CategoryNames, PlaceKeywords(business));
        businesses.Add(business);
        audit.Record(actor, isPlace ? "place.register" : "business.register", "Business", business.Id, new { business.Name, business.Status, business.Kind });
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                break;
            }
            catch (UniqueConstraintException) when (attempt < 6)
            {
                // Otro registro simultáneo con el mismo nombre en el mismo municipio tomó el slug: se genera el siguiente.
                // Si la carrera se repite (varios registros a la vez compiten por el mismo "-2"), se agrega un sufijo
                // aleatorio para romper el empate.
                var slug = await GenerateUniqueSlugAsync(data.Name, data.Municipality.Name, null, cancellationToken);
                business.Slug = attempt == 1 ? slug : $"{slug}-{Guid.NewGuid().ToString("N")[..4]}";
                businesses.Add(business);
            }
        }

        return Result.Success(new BusinessRegistrationResult(business.Id, business.Slug, business.Status));
    }

    public async Task<Result<BusinessEditDto>> GetForEditAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result<BusinessEditDto>.NotFound();
        }

        var municipality = await geography.GetMunicipalityAsync(business.MunicipalityCode, cancellationToken);
        var input = new BusinessInput
        {
            Name = business.Name,
            ShortDescription = business.ShortDescription,
            Description = business.Description,
            PrimaryCategoryId = business.PrimaryCategoryId,
            SecondaryCategoryIds = business.SecondaryCategories.Select(c => c.CategoryId).ToList(),
            DepartmentCode = municipality?.DepartmentCode,
            MunicipalityCode = business.MunicipalityCode,
            Address = business.Address,
            Neighborhood = business.Neighborhood,
            Latitude = business.Latitude,
            Longitude = business.Longitude,
            Phone = business.Phone,
            WhatsApp = business.WhatsApp,
            Email = business.Email,
            Website = business.Website,
            FacebookUrl = business.FacebookUrl,
            InstagramUrl = business.InstagramUrl,
            TikTokUrl = business.TikTokUrl,
            XUrl = business.XUrl,
            YouTubeUrl = business.YouTubeUrl,
            Kind = business.Kind,
            Place = business.Place is { } p
                ? new PlaceInput
                {
                    Type = p.Type,
                    History = p.History,
                    VisitorInfo = p.VisitorInfo,
                    Admission = p.Admission,
                    SuggestedDuration = p.SuggestedDuration,
                    BestTimeToVisit = p.BestTimeToVisit,
                    Accessibility = p.Accessibility,
                    FeaturesText = string.Join('\n', p.Features),
                    SeoTitle = p.SeoTitle,
                    SeoDescription = p.SeoDescription
                }
                : new PlaceInput()
        };
        return Result.Success(new BusinessEditDto(business.Id, business.Slug, business.Status, business.StatusReason, input));
    }

    public async Task<Result<string>> UpdateAsync(Actor actor, Guid businessId, BusinessInput input, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result<string>.NotFound();
        }

        // El tipo de ficha no cambia al editar.
        var validated = await ValidateAsync(input, business.Kind, cancellationToken);
        if (!validated.Succeeded)
        {
            return Result<string>.From(validated);
        }

        var data = validated.Value!;
        var nameChanged = !string.Equals(business.Name, data.Name, StringComparison.Ordinal) || business.MunicipalityCode != data.Municipality.Code;
        Apply(business, data);

        if (nameChanged)
        {
            var newSlug = await GenerateUniqueSlugAsync(data.Name, data.Municipality.Name, business.Id, cancellationToken);
            if (newSlug != business.Slug)
            {
                await businesses.RemoveSlugHistoryAsync(newSlug, business.Id, cancellationToken);
                businesses.AddSlugHistory(new BusinessSlugHistory { OldSlug = business.Slug, BusinessId = business.Id, CreatedAt = clock.UtcNow });
                business.Slug = newSlug;
            }
        }

        business.SearchKeywords = BuildKeywords(data.CategoryNames,
            (await businesses.GetServiceNamesAsync(business.Id, cancellationToken)).Concat(PlaceKeywords(business)));
        audit.Record(actor, business.IsPlace ? "place.update" : "business.update", "Business", business.Id);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(business.Slug);
    }

    public Task<IReadOnlyList<OwnedBusinessRow>> ListOwnedAsync(Guid userId, CancellationToken cancellationToken = default) =>
        businesses.ListOwnedAsync(userId, cancellationToken);

    public async Task<Result> SetVisibilityAsync(Actor actor, Guid businessId, bool published, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        if (business.Status is BusinessStatus.Suspended or BusinessStatus.UnderReview)
        {
            return Result.Invalid("Este negocio está en revisión o suspendido; solo un administrador puede cambiar su estado.");
        }

        if (published)
        {
            if (business.OwnerId is null)
            {
                return Result.Invalid("El negocio no tiene propietario.");
            }

            business.Publish(clock.UtcNow);
        }
        else
        {
            business.Status = BusinessStatus.Unpublished;
            business.StatusReason = "Despublicado por el propietario.";
        }

        audit.Record(actor, published ? "business.publish" : "business.unpublish", "Business", business.Id);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<ScheduleDto>> GetScheduleAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithScheduleAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result<ScheduleDto>.NotFound();
        }

        var today = DateOnly.FromDateTime(clock.ColombiaNow());
        return Result.Success(new ScheduleDto(
            business.Id,
            business.Name,
            business.Slug,
            business.Hours.OrderBy(h => Array.IndexOf(OpeningHours.WeekOrder, h.Day)).ThenBy(h => h.OpensAt)
                .Select(h => new HourInterval(h.Day, h.OpensAt, h.ClosesAt)).ToList(),
            business.HourExceptions.Where(e => e.Date >= today).OrderBy(e => e.Date)
                .Select(e => new HourExceptionDto(e.Id, e.Date, e.IsClosed, e.OpensAt, e.ClosesAt, e.Note)).ToList()));
    }

    public async Task<Result> SaveWeeklyHoursAsync(Actor actor, Guid businessId, IReadOnlyList<HourIntervalInput> intervals, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithScheduleAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var complete = intervals.Where(i => i.OpensAt is not null || i.ClosesAt is not null).ToList();
        if (complete.Any(i => i.OpensAt is null || i.ClosesAt is null))
        {
            return Result.Invalid("Cada intervalo debe tener hora de apertura y de cierre.");
        }

        if (complete.Any(i => !Enum.IsDefined(i.Day)))
        {
            return Result.Invalid("Día inválido.");
        }

        var parsed = complete.Select(i => new HourInterval(i.Day, i.OpensAt!.Value, i.ClosesAt!.Value)).ToList();
        var errors = OpeningHours.Validate(parsed);
        if (errors.Count > 0)
        {
            return Result.Invalid(errors.Select(e => new Error(string.Empty, e)));
        }

        foreach (var hour in business.Hours.ToList())
        {
            business.Hours.Remove(hour);
        }

        foreach (var interval in parsed)
        {
            business.Hours.Add(new BusinessHour { BusinessId = business.Id, Day = interval.Day, OpensAt = interval.OpensAt, ClosesAt = interval.ClosesAt });
        }

        business.UpdatedAt = clock.UtcNow;
        audit.Record(actor, "business.hours", "Business", business.Id, new { intervals = parsed.Count });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> AddExceptionAsync(Actor actor, Guid businessId, HourExceptionInput input, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithScheduleAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var today = DateOnly.FromDateTime(clock.ColombiaNow());
        var errors = new ValidationErrors();
        if (input.Date is null)
        {
            errors.Add(nameof(HourExceptionInput.Date), "Selecciona la fecha.");
        }
        else
        {
            errors.AddIf(input.Date < today, nameof(HourExceptionInput.Date), "La fecha no puede estar en el pasado.");
            errors.AddIf(input.Date > today.AddDays(365), nameof(HourExceptionInput.Date), "La fecha no puede superar un año.");
            errors.AddIf(business.HourExceptions.Any(e => e.Date == input.Date), nameof(HourExceptionInput.Date), "Ya existe una excepción para esta fecha.");
        }

        if (!input.IsClosed)
        {
            errors.AddIf(input.OpensAt is null || input.ClosesAt is null, nameof(HourExceptionInput.OpensAt), "Indica la hora de apertura y cierre.");
            errors.AddIf(input.OpensAt is not null && input.OpensAt == input.ClosesAt, nameof(HourExceptionInput.ClosesAt), "La hora de cierre debe ser distinta de la de apertura.");
        }

        if (errors.HasErrors)
        {
            return errors.ToResult();
        }

        business.HourExceptions.Add(new BusinessHourException
        {
            BusinessId = business.Id,
            Date = input.Date!.Value,
            IsClosed = input.IsClosed,
            OpensAt = input.IsClosed ? null : input.OpensAt,
            ClosesAt = input.IsClosed ? null : input.ClosesAt,
            Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim()
        });
        business.UpdatedAt = clock.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> RemoveExceptionAsync(Actor actor, Guid businessId, Guid exceptionId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithScheduleAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var exception = business.HourExceptions.FirstOrDefault(e => e.Id == exceptionId);
        if (exception is null)
        {
            return Result.NotFound();
        }

        business.HourExceptions.Remove(exception);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<ServicesDto>> GetServicesAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithServicesAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result<ServicesDto>.NotFound();
        }

        var limits = await planLimits.GetForBusinessAsync(business.Id, cancellationToken);
        var services = business.Services.OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.PriceFrom, s.SortOrder)
            {
                CategoryId = s.CategoryId,
                Images = s.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt).Select(i => new ServiceImageDto(i.Id, storage.GetPublicUrl(i.StorageKey))).ToList()
            }).ToList();
        var counts = services.Where(s => s.CategoryId is not null).GroupBy(s => s.CategoryId!.Value).ToDictionary(g => g.Key, g => g.Count());
        var menuCategories = business.OfferingCategories.OrderBy(c => c.SortOrder).ThenBy(c => c.CreatedAt)
            .Select(c => new OfferingCategoryDto(c.Id, c.Name, c.SortOrder, counts.GetValueOrDefault(c.Id))).ToList();
        return Result.Success(new ServicesDto(business.Id, business.Name, business.Slug, services, limits.MaxServices, limits.PlanName)
        {
            MaxProductImages = limits.MaxProductImages,
            MaxCategories = limits.MaxProductCategories,
            Categories = menuCategories,
            SuggestedCategories = menuCategories.Count == 0 && limits.MaxProductCategories > 0
                ? MenuGrouping.SuggestFromDescriptions(services).Take(limits.MaxProductCategories).ToList()
                : []
        });
    }

    public async Task<Result> AddServiceAsync(Actor actor, Guid businessId, ServiceInput input, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithServicesAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var validation = ValidateService(input);
        if (!validation.Succeeded)
        {
            return validation;
        }

        var limits = await planLimits.GetForBusinessAsync(business.Id, cancellationToken);
        if (business.Services.Count >= limits.MaxServices)
        {
            return Result.Invalid($"Tu plan {limits.PlanName} permite hasta {limits.MaxServices} servicios. Mejora tu plan para agregar más.");
        }

        business.Services.Add(new BusinessOffering
        {
            BusinessId = business.Id,
            Name = input.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            PriceFrom = input.PriceFrom,
            SortOrder = input.SortOrder,
            CategoryId = limits.MaxProductCategories > 0 ? OwnCategory(business, input.CategoryId) : null
        });
        await RefreshKeywordsAsync(business, business.Services.Select(s => s.Name).ToList(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UpdateServiceAsync(Actor actor, Guid businessId, Guid serviceId, ServiceInput input, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithServicesAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var service = business.Services.FirstOrDefault(s => s.Id == serviceId);
        if (service is null)
        {
            return Result.NotFound();
        }

        var validation = ValidateService(input);
        if (!validation.Succeeded)
        {
            return validation;
        }

        service.Name = input.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        service.PriceFrom = input.PriceFrom;
        service.SortOrder = input.SortOrder;
        // Sin el beneficio de categorías la asignación se conserva tal cual (el formulario no la muestra).
        if ((await planLimits.GetForBusinessAsync(business.Id, cancellationToken)).MaxProductCategories > 0)
        {
            service.CategoryId = OwnCategory(business, input.CategoryId);
        }

        await RefreshKeywordsAsync(business, business.Services.Select(s => s.Name).ToList(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteServiceAsync(Actor actor, Guid businessId, Guid serviceId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithServicesAsync(businessId, cancellationToken);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var service = business.Services.FirstOrDefault(s => s.Id == serviceId);
        if (service is null)
        {
            return Result.NotFound();
        }

        var imageKeys = service.Images.Select(i => i.StorageKey).ToList();
        business.Services.Remove(service);
        await RefreshKeywordsAsync(business, business.Services.Select(s => s.Name).ToList(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        foreach (var key in imageKeys)
        {
            await storage.DeleteAsync(key, cancellationToken);
        }

        return Result.Success();
    }

    internal static bool CanManage(Actor actor, Business business) => actor.IsAdmin || business.IsOwnedBy(actor.UserId);

    private static Result ValidateService(ServiceInput input)
    {
        var errors = new ValidationErrors();
        var name = input.Name?.Trim() ?? string.Empty;
        errors.AddIf(name.Length is < 2 or > 100, nameof(ServiceInput.Name), "El nombre debe tener entre 2 y 100 caracteres.");
        errors.AddIf(input.Description?.Length > 500, nameof(ServiceInput.Description), "La descripción no puede superar 500 caracteres.");
        errors.AddIf(input.PriceFrom is < 0, nameof(ServiceInput.PriceFrom), "Precio inválido.");
        return errors.ToResult();
    }

    private async Task RefreshKeywordsAsync(Business business, IReadOnlyList<string> serviceNames, CancellationToken cancellationToken)
    {
        var categoryNames = new List<string>();
        foreach (var id in business.SecondaryCategories.Select(c => c.CategoryId).Prepend(business.PrimaryCategoryId))
        {
            var category = await categories.GetActiveByIdAsync(id, cancellationToken);
            if (category is not null)
            {
                categoryNames.Add(category.Name);
            }
        }

        business.SearchKeywords = BuildKeywords(categoryNames, serviceNames.Concat(PlaceKeywords(business)));
        business.UpdatedAt = clock.UtcNow;
    }

    /// <summary>Tipo y características del lugar como palabras clave (la historia completa no se indexa: es contenido editorial largo).</summary>
    private static IEnumerable<string> PlaceKeywords(Business business) =>
        business.Place is { } p ? p.Features.Prepend(PlaceTypeNames.Name(p.Type)).Prepend("lugar de interés turismo") : [];

    private static string BuildKeywords(IEnumerable<string> categoryNames, IEnumerable<string> serviceNames)
    {
        var text = string.Join(' ', categoryNames.Concat(serviceNames).Distinct());
        return text.Length > 4000 ? text[..4000] : text;
    }

    private sealed record ValidatedBusiness(
        string Name, string ShortDescription, string? Description, int PrimaryCategoryId, IReadOnlyList<int> SecondaryCategoryIds,
        IReadOnlyList<string> CategoryNames, MunicipalityDto Municipality, string Address, string? Neighborhood, double Latitude, double Longitude,
        string? Phone, string? WhatsApp, string? Email, string? Website, string? Facebook, string? Instagram, string? TikTok, string? X, string? YouTube,
        PlaceProfile? Place);

    private async Task<Result<ValidatedBusiness>> ValidateAsync(BusinessInput input, ListingKind kind, CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors();
        var name = input.Name?.Trim() ?? string.Empty;
        var shortDescription = input.ShortDescription?.Trim() ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        errors.AddIf(name.Length is < 2 or > 120, nameof(BusinessInput.Name), "El nombre debe tener entre 2 y 120 caracteres.");
        errors.AddIf(shortDescription.Length is < 20 or > 200, nameof(BusinessInput.ShortDescription), "La descripción corta debe tener entre 20 y 200 caracteres.");
        errors.AddIf(description?.Length > 4000, nameof(BusinessInput.Description), "La descripción no puede superar 4.000 caracteres.");

        var categoryNames = new List<string>();
        CategoryDto? primary = input.PrimaryCategoryId is { } pid ? await categories.GetActiveByIdAsync(pid, cancellationToken) : null;
        if (primary is null)
        {
            errors.Add(nameof(BusinessInput.PrimaryCategoryId), "Selecciona una categoría principal válida.");
        }
        else
        {
            categoryNames.Add(primary.Name);
        }

        var secondary = (input.SecondaryCategoryIds ?? []).Distinct().Where(id => id != input.PrimaryCategoryId).ToList();
        if (secondary.Count > Business.MaxSecondaryCategories)
        {
            errors.Add(nameof(BusinessInput.SecondaryCategoryIds), $"Puedes elegir hasta {Business.MaxSecondaryCategories} categorías secundarias.");
        }

        foreach (var id in secondary)
        {
            var category = await categories.GetActiveByIdAsync(id, cancellationToken);
            if (category is null)
            {
                errors.Add(nameof(BusinessInput.SecondaryCategoryIds), "Una de las categorías secundarias no es válida.");
                break;
            }

            categoryNames.Add(category.Name);
        }

        var municipality = await geography.GetMunicipalityAsync(input.MunicipalityCode, cancellationToken);
        if (municipality is null || (input.DepartmentCode is not null && municipality.DepartmentCode != input.DepartmentCode))
        {
            errors.Add(nameof(BusinessInput.MunicipalityCode), "Selecciona un municipio válido.");
        }

        var address = input.Address?.Trim() ?? string.Empty;
        errors.AddIf(address.Length is < 5 or > 200, nameof(BusinessInput.Address), "La dirección debe tener entre 5 y 200 caracteres.");

        if (input.Latitude is not { } lat || input.Longitude is not { } lng || !GeoPoint.IsInColombia(lat, lng))
        {
            errors.Add(nameof(BusinessInput.Latitude), "La ubicación debe estar dentro de Colombia.");
            lat = 0;
            lng = 0;
        }
        else if (municipality is not null &&
                 GeoPoint.DistanceMeters(lat, lng, municipality.Latitude, municipality.Longitude) > MaxDistanceFromMunicipalityKm * 1000)
        {
            errors.Add(nameof(BusinessInput.Latitude), $"La ubicación está a más de {MaxDistanceFromMunicipalityKm:0} km de {municipality.Name}. Verifica el municipio o el punto en el mapa.");
        }

        var phone = NormalizePhone(input.Phone, nameof(BusinessInput.Phone), errors);
        var whatsApp = NormalizePhone(input.WhatsApp, nameof(BusinessInput.WhatsApp), errors);
        if (whatsApp is not null && !ColombianPhone.IsMobile(whatsApp))
        {
            errors.Add(nameof(BusinessInput.WhatsApp), "WhatsApp debe ser un número celular (3xx).");
        }

        string? email = null;
        if (!string.IsNullOrWhiteSpace(input.Email))
        {
            email = input.Email.Trim();
            errors.AddIf(!EmailQueue.IsValidAddress(email), nameof(BusinessInput.Email), "Correo de contacto inválido.");
        }

        // Un lugar público puede no tener teléfono ni correo; un comercio necesita al menos un medio de contacto.
        errors.AddIf(kind == ListingKind.Business && phone is null && whatsApp is null && email is null, nameof(BusinessInput.Phone),
            "Ingresa al menos un medio de contacto: teléfono, WhatsApp o correo.");
        var place = kind == ListingKind.Place ? ValidatePlace(input.Place ?? new PlaceInput(), errors) : null;

        var website = NormalizeUrl(input.Website, null, nameof(BusinessInput.Website), "Sitio web inválido.", errors);
        var facebook = NormalizeUrl(input.FacebookUrl, WebUrl.FacebookDomains, nameof(BusinessInput.FacebookUrl), "Debe ser un enlace de Facebook.", errors);
        var instagram = NormalizeUrl(input.InstagramUrl, WebUrl.InstagramDomains, nameof(BusinessInput.InstagramUrl), "Debe ser un enlace de Instagram.", errors);
        var tiktok = NormalizeUrl(input.TikTokUrl, WebUrl.TikTokDomains, nameof(BusinessInput.TikTokUrl), "Debe ser un enlace de TikTok.", errors);
        var x = NormalizeUrl(input.XUrl, WebUrl.XDomains, nameof(BusinessInput.XUrl), "Debe ser un enlace de X.", errors);
        var youtube = NormalizeUrl(input.YouTubeUrl, WebUrl.YouTubeDomains, nameof(BusinessInput.YouTubeUrl), "Debe ser un enlace de YouTube.", errors);

        if (errors.HasErrors)
        {
            return Result<ValidatedBusiness>.Invalid(errors.Items);
        }

        return Result.Success(new ValidatedBusiness(name, shortDescription, description, primary!.Id, secondary, categoryNames, municipality!,
            address, string.IsNullOrWhiteSpace(input.Neighborhood) ? null : input.Neighborhood.Trim(), lat, lng,
            phone, whatsApp, email, website, facebook, instagram, tiktok, x, youtube, place));
    }

    private static PlaceProfile ValidatePlace(PlaceInput input, ValidationErrors errors)
    {
        static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        var prefix = nameof(BusinessInput.Place) + ".";
        var profile = new PlaceProfile
        {
            Type = Enum.IsDefined(input.Type) ? input.Type : PlaceType.Other,
            History = Clean(input.History),
            VisitorInfo = Clean(input.VisitorInfo),
            Admission = Clean(input.Admission),
            SuggestedDuration = Clean(input.SuggestedDuration),
            BestTimeToVisit = Clean(input.BestTimeToVisit),
            Accessibility = Clean(input.Accessibility),
            Features = PlaceInput.ParseFeatures(input.FeaturesText),
            SeoTitle = Clean(input.SeoTitle),
            SeoDescription = Clean(input.SeoDescription)
        };
        errors.AddIf(profile.History?.Length > 8000, prefix + nameof(PlaceInput.History), "La historia no puede superar 8.000 caracteres.");
        errors.AddIf(profile.VisitorInfo?.Length > 3000, prefix + nameof(PlaceInput.VisitorInfo), "La información para visitantes no puede superar 3.000 caracteres.");
        errors.AddIf(profile.Admission?.Length > 500, prefix + nameof(PlaceInput.Admission), "Máximo 500 caracteres.");
        errors.AddIf(profile.SuggestedDuration?.Length > 60, prefix + nameof(PlaceInput.SuggestedDuration), "Máximo 60 caracteres.");
        errors.AddIf(profile.BestTimeToVisit?.Length > 200, prefix + nameof(PlaceInput.BestTimeToVisit), "Máximo 200 caracteres.");
        errors.AddIf(profile.Accessibility?.Length > 1000, prefix + nameof(PlaceInput.Accessibility), "Máximo 1.000 caracteres.");
        errors.AddIf(profile.SeoTitle?.Length > 70, prefix + nameof(PlaceInput.SeoTitle), "El título SEO no puede superar 70 caracteres.");
        errors.AddIf(profile.SeoDescription?.Length > 160, prefix + nameof(PlaceInput.SeoDescription), "La meta descripción no puede superar 160 caracteres.");
        return profile;
    }

    private static string? NormalizePhone(string? value, string field, ValidationErrors errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (ColombianPhone.TryNormalize(value, out var e164))
        {
            return e164;
        }

        errors.Add(field, "Número inválido. Usa 10 dígitos: celular 3xx xxx xxxx o fijo 60x xxx xxxx.");
        return null;
    }

    private static string? NormalizeUrl(string? value, IReadOnlyCollection<string>? domains, string field, string message, ValidationErrors errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var ok = domains is null ? WebUrl.TryNormalize(value, out var url) : WebUrl.TryNormalizeForDomains(value, domains, out url);
        if (ok)
        {
            return url;
        }

        errors.Add(field, message);
        return null;
    }

    private static void Apply(Business business, ValidatedBusiness data)
    {
        business.Name = data.Name;
        business.NormalizedName = TextUtils.NormalizeForComparison(data.Name);
        business.ShortDescription = data.ShortDescription;
        business.Description = data.Description;
        business.PrimaryCategoryId = data.PrimaryCategoryId;
        var existing = business.SecondaryCategories.Select(c => c.CategoryId).ToHashSet();
        foreach (var link in business.SecondaryCategories.Where(c => !data.SecondaryCategoryIds.Contains(c.CategoryId)).ToList())
        {
            business.SecondaryCategories.Remove(link);
        }

        foreach (var id in data.SecondaryCategoryIds.Where(id => !existing.Contains(id)))
        {
            business.SecondaryCategories.Add(new BusinessCategory { BusinessId = business.Id, CategoryId = id });
        }

        business.MunicipalityCode = data.Municipality.Code;
        business.Address = data.Address;
        business.Neighborhood = data.Neighborhood;
        business.Location = GeoPoint.Create(data.Latitude, data.Longitude);
        business.Phone = data.Phone;
        business.WhatsApp = data.WhatsApp;
        business.Email = data.Email;
        business.Website = data.Website;
        business.FacebookUrl = data.Facebook;
        business.InstagramUrl = data.Instagram;
        business.TikTokUrl = data.TikTok;
        business.XUrl = data.X;
        business.YouTubeUrl = data.YouTube;

        if (data.Place is { } place)
        {
            if (business.Place is null)
            {
                business.Place = place;
            }
            else
            {
                business.Place.Type = place.Type;
                business.Place.History = place.History;
                business.Place.VisitorInfo = place.VisitorInfo;
                business.Place.Admission = place.Admission;
                business.Place.SuggestedDuration = place.SuggestedDuration;
                business.Place.BestTimeToVisit = place.BestTimeToVisit;
                business.Place.Accessibility = place.Accessibility;
                business.Place.Features = place.Features;
                business.Place.SeoTitle = place.SeoTitle;
                business.Place.SeoDescription = place.SeoDescription;
            }
        }
    }

    private async Task<string> GenerateUniqueSlugAsync(string name, string municipalityName, Guid? excludeId, CancellationToken cancellationToken)
    {
        var baseSlug = TextUtils.Slugify($"{name} {municipalityName}", 90);
        var candidate = baseSlug;
        for (var i = 2; await businesses.SlugInUseAsync(candidate, excludeId, cancellationToken); i++)
        {
            candidate = $"{baseSlug}-{i}";
        }

        return candidate;
    }
}
