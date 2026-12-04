using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Businesses;

/// <summary>Registro y gestión de negocios.</summary>
public interface IBusinessService
{
    /// <summary>Registra un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>BusinessRegistrationResult</c>).</returns>
    Task<Result<BusinessRegistrationResult>> RegisterAsync(Actor actor, BusinessInput input, CancellationToken cancellationToken = default);

    /// <summary>Obtiene un negocio para editarlo.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>BusinessEditDto</c>).</returns>
    Task<Result<BusinessEditDto>> GetForEditAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Actualiza un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>string</c>).</returns>
    Task<Result<string>> UpdateAsync(Actor actor, Guid businessId, BusinessInput input, CancellationToken cancellationToken = default);

    /// <summary>Negocios del usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<OwnedBusinessRow>> ListOwnedAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Publica o despublica un negocio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="published">Si está publicado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SetVisibilityAsync(Actor actor, Guid businessId, bool published, CancellationToken cancellationToken = default);

    /// <summary>Obtiene el horario.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>ScheduleDto</c>).</returns>
    Task<Result<ScheduleDto>> GetScheduleAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Guarda el horario semanal.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="intervals">Intervalos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SaveWeeklyHoursAsync(Actor actor, Guid businessId, IReadOnlyList<HourIntervalInput> intervals, CancellationToken cancellationToken = default);

    /// <summary>Agrega una excepción de horario.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> AddExceptionAsync(Actor actor, Guid businessId, HourExceptionInput input, CancellationToken cancellationToken = default);

    /// <summary>Elimina una excepción de horario.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="exceptionId">Identificador de la excepción.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> RemoveExceptionAsync(Actor actor, Guid businessId, Guid exceptionId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene los productos y servicios.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>ServicesDto</c>).</returns>
    Task<Result<ServicesDto>> GetServicesAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Agrega un producto o servicio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> AddServiceAsync(Actor actor, Guid businessId, ServiceInput input, CancellationToken cancellationToken = default);

    /// <summary>Actualiza un producto o servicio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="serviceId">Identificador del producto o servicio.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UpdateServiceAsync(Actor actor, Guid businessId, Guid serviceId, ServiceInput input, CancellationToken cancellationToken = default);

    /// <summary>Elimina un producto o servicio.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="serviceId">Identificador del producto o servicio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> DeleteServiceAsync(Actor actor, Guid businessId, Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Crea una categoría de productos.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="name">Nombre.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> AddOfferingCategoryAsync(Actor actor, Guid businessId, string name, CancellationToken cancellationToken = default);

    /// <summary>Cambia el nombre de una categoría de productos.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="name">Nombre.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> RenameOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, string name, CancellationToken cancellationToken = default);

    /// <summary>Elimina una categoría de productos.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> DeleteOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, CancellationToken cancellationToken = default);

    /// <summary>Cambia el orden de una categoría de productos.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="direction">Dirección del movimiento.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> MoveOfferingCategoryAsync(Actor actor, Guid businessId, Guid categoryId, int direction, CancellationToken cancellationToken = default);

    /// <summary>Asigna productos a una categoría.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="serviceIds">Identificadores de los productos y servicios.</param>
    /// <param name="categoryId">Identificador de la categoría.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>int</c>).</returns>
    Task<Result<int>> AssignOfferingsAsync(Actor actor, Guid businessId, IReadOnlyCollection<Guid> serviceIds, Guid? categoryId, CancellationToken cancellationToken = default);

    /// <summary>Crea categorías a partir de las descripciones repetidas.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>int</c>).</returns>
    Task<Result<int>> CreateCategoriesFromDescriptionsAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IBusinessService"/>.</summary>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="categories">Dependencia <see cref="ICategoryService"/>.</param>
/// <param name="geography">Dependencia <see cref="IGeographyService"/>.</param>
/// <param name="planLimits">Dependencia <see cref="IPlanLimitService"/>.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="storage">Dependencia <see cref="IFileStorage"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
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
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly ICategoryService _categories = categories ?? throw new ArgumentNullException(nameof(categories));
    private readonly IGeographyService _geography = geography ?? throw new ArgumentNullException(nameof(geography));
    private readonly IPlanLimitService _planLimits = planLimits ?? throw new ArgumentNullException(nameof(planLimits));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IFileStorage _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <summary>Distancia para detectar duplicados, en metros.</summary>
    public const double DuplicateRadiusMeters = 150;

    /// <summary>Distancia máxima al municipio, en kilómetros.</summary>
    public const double MaxDistanceFromMunicipalityKm = 60;

    /// <summary>Máximo de registros por día.</summary>
    public const int MaxRegistrationsPerDay = 10;

    /// <inheritdoc />
    public async Task<Result<BusinessRegistrationResult>> RegisterAsync(Actor actor, BusinessInput input, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(actor.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status != UserStatus.Active)
        {
            return Result<BusinessRegistrationResult>.Forbidden();
        }

        if (!user.IsEmailVerified)
        {
            return Result<BusinessRegistrationResult>.Forbidden(ErrorMessages.DebesVerificarTuCorreoAntesDeRegistrarUn);
        }

        var isPlace = input.Kind == ListingKind.Place;
        if (isPlace && !actor.IsAdmin)
        {
            return Result<BusinessRegistrationResult>.Forbidden(ErrorMessages.SoloLosAdministradoresPuedenRegistrarLugaresDeInteres);
        }

        var now = _clock.UtcNow;
        if (!actor.IsAdmin && await _businesses.CountCreatedByOwnerSinceAsync(actor.UserId, now.AddDays(-1), cancellationToken).ConfigureAwait(false) >= MaxRegistrationsPerDay)
        {
            return Result<BusinessRegistrationResult>.Invalid(ErrorMessages.Format(ErrorMessages.AlcanzasteElLimiteDeNegociosRegistradosEn24, MaxRegistrationsPerDay));
        }

        var validated = await ValidateAsync(input, input.Kind, cancellationToken).ConfigureAwait(false);
        if (!validated.Succeeded)
        {
            return Result<BusinessRegistrationResult>.From(validated);
        }

        var data = validated.Value!;
        // Los lugares de interés no tienen propietario comercial: los gestionan los administradores.
        var business = new Business { Kind = input.Kind, OwnerId = isPlace ? null : actor.UserId };
        Apply(business, data);
        business.Slug = await GenerateUniqueSlugAsync(data.Name, data.Municipality.Name, null, cancellationToken).ConfigureAwait(false);

        var phones = new[] { business.Phone, business.WhatsApp }.Where(p => p is not null).Cast<string>().ToList();
        var duplicate = await _businesses.HasPossibleDuplicateAsync(business.NormalizedName, business.Location, DuplicateRadiusMeters, phones, null, cancellationToken).ConfigureAwait(false);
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
        _businesses.Add(business);
        _audit.Record(actor, isPlace ? "place.register" : "business.register", "Business", business.Id, new { business.Name, business.Status, business.Kind });
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                break;
            }
            catch (UniqueConstraintException) when (attempt < 6)
            {
                // Otro registro simultáneo con el mismo nombre en el mismo municipio tomó el slug: se genera el siguiente.
                // Si la carrera se repite (varios registros a la vez compiten por el mismo "-2"), se agrega un sufijo
                // aleatorio para romper el empate.
                var slug = await GenerateUniqueSlugAsync(data.Name, data.Municipality.Name, null, cancellationToken).ConfigureAwait(false);
                business.Slug = attempt == 1 ? slug : $"{slug}-{Guid.NewGuid().ToString("N")[..4]}";
                _businesses.Add(business);
            }
        }

        return Result.Success(new BusinessRegistrationResult(business.Id, business.Slug, business.Status));
    }

    /// <inheritdoc />
    public async Task<Result<BusinessEditDto>> GetForEditAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result<BusinessEditDto>.NotFound();
        }

        var municipality = await _geography.GetMunicipalityAsync(business.MunicipalityCode, cancellationToken).ConfigureAwait(false);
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

    /// <inheritdoc />
    public async Task<Result<string>> UpdateAsync(Actor actor, Guid businessId, BusinessInput input, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result<string>.NotFound();
        }

        // El tipo de ficha no cambia al editar.
        var validated = await ValidateAsync(input, business.Kind, cancellationToken).ConfigureAwait(false);
        if (!validated.Succeeded)
        {
            return Result<string>.From(validated);
        }

        var data = validated.Value!;
        var nameChanged = !string.Equals(business.Name, data.Name, StringComparison.Ordinal) || business.MunicipalityCode != data.Municipality.Code;
        Apply(business, data);

        if (nameChanged)
        {
            var newSlug = await GenerateUniqueSlugAsync(data.Name, data.Municipality.Name, business.Id, cancellationToken).ConfigureAwait(false);
            if (newSlug != business.Slug)
            {
                await _businesses.RemoveSlugHistoryAsync(newSlug, business.Id, cancellationToken).ConfigureAwait(false);
                _businesses.AddSlugHistory(new BusinessSlugHistory { OldSlug = business.Slug, BusinessId = business.Id, CreatedAt = _clock.UtcNow });
                business.Slug = newSlug;
            }
        }

        business.SearchKeywords = BuildKeywords(data.CategoryNames,
            (await _businesses.GetServiceNamesAsync(business.Id, cancellationToken).ConfigureAwait(false)).Concat(PlaceKeywords(business)));
        _audit.Record(actor, business.IsPlace ? "place.update" : "business.update", "Business", business.Id);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(business.Slug);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<OwnedBusinessRow>> ListOwnedAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _businesses.ListOwnedAsync(userId, cancellationToken);

    /// <inheritdoc />
    public async Task<Result> SetVisibilityAsync(Actor actor, Guid businessId, bool published, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        if (business.Status is BusinessStatus.Suspended or BusinessStatus.UnderReview)
        {
            return Result.Invalid(ErrorMessages.EsteNegocioEstaEnRevisionOSuspendidoSolo);
        }

        if (published)
        {
            if (business.OwnerId is null)
            {
                return Result.Invalid(ErrorMessages.ElNegocioNoTienePropietario);
            }

            business.Publish(_clock.UtcNow);
        }
        else
        {
            business.Status = BusinessStatus.Unpublished;
            business.StatusReason = "Despublicado por el propietario.";
        }

        _audit.Record(actor, published ? "business.publish" : "business.unpublish", "Business", business.Id);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<ScheduleDto>> GetScheduleAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithScheduleAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result<ScheduleDto>.NotFound();
        }

        var today = DateOnly.FromDateTime(_clock.ColombiaNow());
        return Result.Success(new ScheduleDto(
            business.Id,
            business.Name,
            business.Slug,
            business.Hours.OrderBy(h => Array.IndexOf(OpeningHours.WeekOrder, h.Day)).ThenBy(h => h.OpensAt)
                .Select(h => new HourInterval(h.Day, h.OpensAt, h.ClosesAt)).ToList(),
            business.HourExceptions.Where(e => e.Date >= today).OrderBy(e => e.Date)
                .Select(e => new HourExceptionDto(e.Id, e.Date, e.IsClosed, e.OpensAt, e.ClosesAt, e.Note)).ToList()));
    }

    /// <inheritdoc />
    public async Task<Result> SaveWeeklyHoursAsync(Actor actor, Guid businessId, IReadOnlyList<HourIntervalInput> intervals, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithScheduleAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var complete = intervals.Where(i => i.OpensAt is not null || i.ClosesAt is not null).ToList();
        if (complete.Any(i => i.OpensAt is null || i.ClosesAt is null))
        {
            return Result.Invalid(ErrorMessages.CadaIntervaloDebeTenerHoraDeAperturaY);
        }

        if (complete.Any(i => !Enum.IsDefined(i.Day)))
        {
            return Result.Invalid(ErrorMessages.DiaInvalido);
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

        business.UpdatedAt = _clock.UtcNow;
        _audit.Record(actor, "business.hours", "Business", business.Id, new { intervals = parsed.Count });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> AddExceptionAsync(Actor actor, Guid businessId, HourExceptionInput input, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithScheduleAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var today = DateOnly.FromDateTime(_clock.ColombiaNow());
        var errors = new ValidationErrors();
        if (input.Date is null)
        {
            errors.Add(nameof(HourExceptionInput.Date), ErrorMessages.SeleccionaLaFecha);
        }
        else
        {
            errors.AddIf(input.Date < today, nameof(HourExceptionInput.Date), ErrorMessages.LaFechaNoPuedeEstarEnElPasado);
            errors.AddIf(input.Date > today.AddDays(365), nameof(HourExceptionInput.Date), ErrorMessages.LaFechaNoPuedeSuperarUnAno);
            errors.AddIf(business.HourExceptions.Any(e => e.Date == input.Date), nameof(HourExceptionInput.Date), ErrorMessages.YaExisteUnaExcepcionParaEstaFecha);
        }

        if (!input.IsClosed)
        {
            errors.AddIf(input.OpensAt is null || input.ClosesAt is null, nameof(HourExceptionInput.OpensAt), ErrorMessages.IndicaLaHoraDeAperturaYCierre);
            errors.AddIf(input.OpensAt is not null && input.OpensAt == input.ClosesAt, nameof(HourExceptionInput.ClosesAt), ErrorMessages.LaHoraDeCierreDebeSerDistintaDe);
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
        business.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> RemoveExceptionAsync(Actor actor, Guid businessId, Guid exceptionId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithScheduleAsync(businessId, cancellationToken).ConfigureAwait(false);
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
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<ServicesDto>> GetServicesAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result<ServicesDto>.NotFound();
        }

        var limits = await _planLimits.GetForBusinessAsync(business.Id, cancellationToken).ConfigureAwait(false);
        var services = business.Services.OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.PriceFrom, s.SortOrder)
            {
                CategoryId = s.CategoryId,
                Images = s.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt).Select(i => new ServiceImageDto(i.Id, _storage.GetPublicUrl(i.StorageKey))).ToList()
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

    /// <inheritdoc />
    public async Task<Result> AddServiceAsync(Actor actor, Guid businessId, ServiceInput input, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var validation = ValidateService(input);
        if (!validation.Succeeded)
        {
            return validation;
        }

        var limits = await _planLimits.GetForBusinessAsync(business.Id, cancellationToken).ConfigureAwait(false);
        if (business.Services.Count >= limits.MaxServices)
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.TuPlanPermiteHastaServiciosMejoraTuPlan, limits.PlanName, limits.MaxServices));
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
        await RefreshKeywordsAsync(business, business.Services.Select(s => s.Name).ToList(), cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> UpdateServiceAsync(Actor actor, Guid businessId, Guid serviceId, ServiceInput input, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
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
        if ((await _planLimits.GetForBusinessAsync(business.Id, cancellationToken).ConfigureAwait(false)).MaxProductCategories > 0)
        {
            service.CategoryId = OwnCategory(business, input.CategoryId);
        }

        await RefreshKeywordsAsync(business, business.Services.Select(s => s.Name).ToList(), cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> DeleteServiceAsync(Actor actor, Guid businessId, Guid serviceId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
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
        await RefreshKeywordsAsync(business, business.Services.Select(s => s.Name).ToList(), cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        foreach (var key in imageKeys)
        {
            await _storage.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
        }

        return Result.Success();
    }

    internal static bool CanManage(Actor actor, Business business) => actor.IsAdmin || business.IsOwnedBy(actor.UserId);

    private static Result ValidateService(ServiceInput input)
    {
        var errors = new ValidationErrors();
        var name = input.Name?.Trim() ?? string.Empty;
        errors.AddIf(name.Length is < 2 or > 100, nameof(ServiceInput.Name), ErrorMessages.ElNombreDebeTenerEntre2Y100);
        errors.AddIf(input.Description?.Length > 500, nameof(ServiceInput.Description), ErrorMessages.LaDescripcionNoPuedeSuperar500Caracteres);
        errors.AddIf(input.PriceFrom is < 0, nameof(ServiceInput.PriceFrom), ErrorMessages.PrecioInvalido);
        return errors.ToResult();
    }

    private async Task RefreshKeywordsAsync(Business business, IReadOnlyList<string> serviceNames, CancellationToken cancellationToken)
    {
        var categoryNames = new List<string>();
        foreach (var id in business.SecondaryCategories.Select(c => c.CategoryId).Prepend(business.PrimaryCategoryId))
        {
            var category = await _categories.GetActiveByIdAsync(id, cancellationToken).ConfigureAwait(false);
            if (category is not null)
            {
                categoryNames.Add(category.Name);
            }
        }

        business.SearchKeywords = BuildKeywords(categoryNames, serviceNames.Concat(PlaceKeywords(business)));
        business.UpdatedAt = _clock.UtcNow;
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
        errors.AddIf(name.Length is < 2 or > 120, nameof(BusinessInput.Name), ErrorMessages.ElNombreDebeTenerEntre2Y120);
        errors.AddIf(shortDescription.Length is < 20 or > 200, nameof(BusinessInput.ShortDescription), ErrorMessages.LaDescripcionCortaDebeTenerEntre20Y);
        errors.AddIf(description?.Length > 4000, nameof(BusinessInput.Description), ErrorMessages.LaDescripcionNoPuedeSuperar4000Caracteres);

        var categoryNames = new List<string>();
        CategoryDto? primary = input.PrimaryCategoryId is { } pid ? await _categories.GetActiveByIdAsync(pid, cancellationToken).ConfigureAwait(false) : null;
        if (primary is null)
        {
            errors.Add(nameof(BusinessInput.PrimaryCategoryId), ErrorMessages.SeleccionaUnaCategoriaPrincipalValida);
        }
        else
        {
            categoryNames.Add(primary.Name);
        }

        var secondary = (input.SecondaryCategoryIds ?? []).Distinct().Where(id => id != input.PrimaryCategoryId).ToList();
        if (secondary.Count > Business.MaxSecondaryCategories)
        {
            errors.Add(nameof(BusinessInput.SecondaryCategoryIds), ErrorMessages.Format(ErrorMessages.PuedesElegirHastaCategoriasSecundarias, Business.MaxSecondaryCategories));
        }

        foreach (var id in secondary)
        {
            var category = await _categories.GetActiveByIdAsync(id, cancellationToken).ConfigureAwait(false);
            if (category is null)
            {
                errors.Add(nameof(BusinessInput.SecondaryCategoryIds), ErrorMessages.UnaDeLasCategoriasSecundariasNoEsValida);
                break;
            }

            categoryNames.Add(category.Name);
        }

        var municipality = await _geography.GetMunicipalityAsync(input.MunicipalityCode, cancellationToken).ConfigureAwait(false);
        if (municipality is null || (input.DepartmentCode is not null && municipality.DepartmentCode != input.DepartmentCode))
        {
            errors.Add(nameof(BusinessInput.MunicipalityCode), ErrorMessages.SeleccionaUnMunicipioValido);
        }

        var address = input.Address?.Trim() ?? string.Empty;
        errors.AddIf(address.Length is < 5 or > 200, nameof(BusinessInput.Address), ErrorMessages.LaDireccionDebeTenerEntre5Y200);

        if (input.Latitude is not { } lat || input.Longitude is not { } lng || !GeoPoint.IsInColombia(lat, lng))
        {
            errors.Add(nameof(BusinessInput.Latitude), ErrorMessages.LaUbicacionDebeEstarDentroDeColombia);
            lat = 0;
            lng = 0;
        }
        else if (municipality is not null &&
                 GeoPoint.DistanceMeters(lat, lng, municipality.Latitude, municipality.Longitude) > MaxDistanceFromMunicipalityKm * 1000)
        {
            errors.Add(nameof(BusinessInput.Latitude), ErrorMessages.Format(ErrorMessages.LaUbicacionEstaAMasDeKmDe, MaxDistanceFromMunicipalityKm, municipality.Name));
        }

        var phone = NormalizePhone(input.Phone, nameof(BusinessInput.Phone), errors);
        var whatsApp = NormalizePhone(input.WhatsApp, nameof(BusinessInput.WhatsApp), errors);
        if (whatsApp is not null && !ColombianPhone.IsMobile(whatsApp))
        {
            errors.Add(nameof(BusinessInput.WhatsApp), ErrorMessages.WhatsAppDebeSerUnNumeroCelular3xx);
        }

        string? email = null;
        if (!string.IsNullOrWhiteSpace(input.Email))
        {
            email = input.Email.Trim();
            errors.AddIf(!EmailQueue.IsValidAddress(email), nameof(BusinessInput.Email), ErrorMessages.CorreoDeContactoInvalido);
        }

        // Un lugar público puede no tener teléfono ni correo; un comercio necesita al menos un medio de contacto.
        errors.AddIf(kind == ListingKind.Business && phone is null && whatsApp is null && email is null, nameof(BusinessInput.Phone),
            ErrorMessages.IngresaAlMenosUnMedioDeContactoTelefono);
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
        errors.AddIf(profile.History?.Length > 8000, prefix + nameof(PlaceInput.History), ErrorMessages.LaHistoriaNoPuedeSuperar8000Caracteres);
        errors.AddIf(profile.VisitorInfo?.Length > 3000, prefix + nameof(PlaceInput.VisitorInfo), ErrorMessages.LaInformacionParaVisitantesNoPuedeSuperar3);
        errors.AddIf(profile.Admission?.Length > 500, prefix + nameof(PlaceInput.Admission), ErrorMessages.Maximo500Caracteres);
        errors.AddIf(profile.SuggestedDuration?.Length > 60, prefix + nameof(PlaceInput.SuggestedDuration), ErrorMessages.Maximo60Caracteres);
        errors.AddIf(profile.BestTimeToVisit?.Length > 200, prefix + nameof(PlaceInput.BestTimeToVisit), ErrorMessages.Maximo200Caracteres);
        errors.AddIf(profile.Accessibility?.Length > 1000, prefix + nameof(PlaceInput.Accessibility), ErrorMessages.Maximo1000Caracteres);
        errors.AddIf(profile.SeoTitle?.Length > 70, prefix + nameof(PlaceInput.SeoTitle), ErrorMessages.ElTituloSEONoPuedeSuperar70Caracteres);
        errors.AddIf(profile.SeoDescription?.Length > 160, prefix + nameof(PlaceInput.SeoDescription), ErrorMessages.LaMetaDescripcionNoPuedeSuperar160Caracteres);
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

        errors.Add(field, ErrorMessages.NumeroInvalidoUsa10DigitosCelular3xxXxx);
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
        for (var i = 2; await _businesses.SlugInUseAsync(candidate, excludeId, cancellationToken).ConfigureAwait(false); i++)
        {
            candidate = $"{baseSlug}-{i}";
        }

        return candidate;
    }
}
