using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Monetization;

namespace LocalBusinessDirectory.Application.Monetization;

/// <summary>Datos del formulario de campaña.</summary>
public sealed class AdCampaignInput
{
    /// <summary>Slug del negocio anunciante.</summary>
    [Display(Name = "Negocio anunciante (slug, opcional)")]
    [StringLength(120)]
    public string? AdvertiserBusinessSlug { get; set; }

    /// <summary>Nombre del anunciante.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaElNombreDelAnunciante))]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Anunciante")]
    public string AdvertiserName { get; set; } = string.Empty;

    /// <summary>Título.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaElTitulo))]
    [StringLength(80, MinimumLength = 3)]
    [Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    /// <summary>Cuerpo.</summary>
    [StringLength(200)]
    [Display(Name = "Texto")]
    public string? Body { get; set; }

    /// <summary>Dirección de destino.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaLaURLDeDestino))]
    [StringLength(300)]
    [Display(Name = "URL de destino (https)")]
    public string TargetUrl { get; set; } = string.Empty;

    /// <summary>Espacio publicitario.</summary>
    [Display(Name = "Espacio")]
    public AdSlot Slot { get; set; } = AdSlot.SearchResults;

    /// <summary>Código DIVIPOLA del departamento.</summary>
    [Display(Name = "Departamento (opcional)")]
    public string? DepartmentCode { get; set; }

    /// <summary>Identificador de la categoría.</summary>
    [Display(Name = "Categoría (opcional)")]
    public int? CategoryId { get; set; }

    /// <summary>Primer día de la vigencia.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IndicaLaFechaDeInicio))]
    [Display(Name = "Inicio")]
    public DateOnly? StartsOn { get; set; }

    /// <summary>Último día de la vigencia.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IndicaLaFechaFinal))]
    [Display(Name = "Fin")]
    public DateOnly? EndsOn { get; set; }

    /// <summary>Precio en pesos colombianos.</summary>
    [Range(0, 1_000_000_000)]
    [Display(Name = "Valor (COP, opcional: genera orden de cobro)")]
    public long? PriceCop { get; set; }
}

/// <summary>Fila del listado de campañas.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="AdvertiserName">Nombre del anunciante.</param>
/// <param name="Title">Título.</param>
/// <param name="Slot">Espacio publicitario.</param>
/// <param name="Status">Estado.</param>
/// <param name="StartsAt">Inicio de la vigencia (UTC).</param>
/// <param name="EndsAt">Fin de la vigencia (UTC).</param>
/// <param name="Impressions">Impresiones.</param>
/// <param name="Clicks">Clics.</param>
/// <param name="OrderNumber">Número de la orden.</param>
/// <param name="OrderStatus">Estado de la orden.</param>
/// <param name="ImageUrl">Dirección de la imagen.</param>
public sealed record AdCampaignRow(Guid Id, string AdvertiserName, string Title, AdSlot Slot, AdStatus Status, DateTime StartsAt, DateTime EndsAt, long Impressions, long Clicks, string? OrderNumber, OrderStatus? OrderStatus, string? ImageUrl)
{
    /// <summary>Proporción de clics por impresión.</summary>
    public double ClickThroughRate => Impressions == 0 ? 0 : Clicks / (double)Impressions;
}

/// <summary>Anuncio listo para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="AdvertiserName">Nombre del anunciante.</param>
/// <param name="Title">Título.</param>
/// <param name="Body">Cuerpo.</param>
/// <param name="ImageUrl">Dirección de la imagen.</param>
/// <param name="Slot">Espacio publicitario.</param>
public sealed record AdDto(Guid Id, string AdvertiserName, string Title, string? Body, string? ImageUrl, AdSlot Slot);

/// <summary>Contexto de la página donde se muestra un anuncio.</summary>
/// <param name="Slot">Espacio publicitario.</param>
/// <param name="DepartmentCode">Código DIVIPOLA del departamento.</param>
/// <param name="CategoryIds">Identificadores de las categorías.</param>
public sealed record AdContext(AdSlot Slot, string? DepartmentCode, IReadOnlyList<int>? CategoryIds);

/// <summary>Persistencia de campañas publicitarias.</summary>
public interface IAdRepository : IRepository<AdCampaign>
{
    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<AdCampaign?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lista las campañas.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<AdCampaignRow>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Elige un anuncio para el contexto.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<AdCampaign?> PickAsync(AdContext context, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Suma una impresión.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task IncrementImpressionsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Suma un clic.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<string?> RegisterClickAsync(Guid id, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Finaliza las campañas vencidas.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> EndExpiredAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}

/// <summary>Gestión y entrega de publicidad.</summary>
public interface IAdvertisingService
{
    /// <summary>Lista las campañas.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<AdCampaignRow>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Obtiene una campaña para editarla.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<AdCampaignInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Crea o actualiza una campaña.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="id">Identificador.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>Guid</c>).</returns>
    Task<Result<Guid>> SaveAsync(Actor actor, Guid? id, AdCampaignInput input, CancellationToken cancellationToken = default);

    /// <summary>Guarda la imagen de una campaña.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="id">Identificador.</param>
    /// <param name="upload">Archivo recibido.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UploadImageAsync(Actor actor, Guid id, ImageUpload upload, CancellationToken cancellationToken = default);

    /// <summary>Cambia el estado de una campaña.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="id">Identificador.</param>
    /// <param name="status">Estado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SetStatusAsync(Actor actor, Guid id, AdStatus status, CancellationToken cancellationToken = default);

    /// <summary>Elige el anuncio para una página y cuenta la impresión.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<AdDto?> ServeAsync(AdContext context, CancellationToken cancellationToken = default);

    /// <summary>Registra un clic y devuelve el destino.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<string?> ClickAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IAdvertisingService"/>.</summary>
/// <param name="ads">Dependencia <see cref="IAdRepository"/>.</param>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="billing">Dependencia <see cref="IBillingRepository"/>.</param>
/// <param name="storage">Dependencia <see cref="IFileStorage"/>.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class AdvertisingService(
    IAdRepository ads,
    IBusinessRepository businesses,
    IBillingRepository billing,
    IFileStorage storage,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdvertisingService
{
    private readonly IAdRepository _ads = ads ?? throw new ArgumentNullException(nameof(ads));
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IBillingRepository _billing = billing ?? throw new ArgumentNullException(nameof(billing));
    private readonly IFileStorage _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public async Task<IReadOnlyList<AdCampaignRow>> ListAsync(CancellationToken cancellationToken = default) =>
        (await _ads.ListAsync(cancellationToken).ConfigureAwait(false)).Select(r => r with { ImageUrl = StoragePaths.Url(_storage, r.ImageUrl) }).ToList();

    /// <inheritdoc />
    public async Task<AdCampaignInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ad = await _ads.FindAsync(id, cancellationToken).ConfigureAwait(false);
        if (ad is null)
        {
            return null;
        }

        return new AdCampaignInput
        {
            AdvertiserBusinessSlug = ad.AdvertiserBusiness?.Slug,
            AdvertiserName = ad.AdvertiserName,
            Title = ad.Title,
            Body = ad.Body,
            TargetUrl = ad.TargetUrl,
            Slot = ad.Slot,
            DepartmentCode = ad.DepartmentCode,
            CategoryId = ad.CategoryId,
            StartsOn = DateOnly.FromDateTime(Domain.Businesses.OpeningHours.ToColombiaTime(ad.StartsAt)),
            EndsOn = DateOnly.FromDateTime(Domain.Businesses.OpeningHours.ToColombiaTime(ad.EndsAt).AddSeconds(-1)),
            PriceCop = ad.PriceCop
        };
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> SaveAsync(Actor actor, Guid? id, AdCampaignInput input, CancellationToken cancellationToken = default)
    {
        var errors = new ValidationErrors();
        errors.AddIf(!Enum.IsDefined(input.Slot), nameof(AdCampaignInput.Slot), ErrorMessages.EspacioInvalido);
        errors.AddIf(input.StartsOn is null || input.EndsOn is null, nameof(AdCampaignInput.EndsOn), ErrorMessages.IndicaLaVigencia);
        errors.AddIf(input.StartsOn > input.EndsOn, nameof(AdCampaignInput.EndsOn), ErrorMessages.LaFechaFinalDebeSerPosteriorALa);
        var targetOk = Uri.TryCreate(input.TargetUrl?.Trim(), UriKind.Absolute, out var target) && target.Scheme == Uri.UriSchemeHttps;
        errors.AddIf(!targetOk, nameof(AdCampaignInput.TargetUrl), ErrorMessages.LaURLDeDestinoDebeComenzarConHttps);

        Guid? advertiserId = null;
        if (!string.IsNullOrWhiteSpace(input.AdvertiserBusinessSlug))
        {
            var business = await _businesses.FindBySlugAsync(input.AdvertiserBusinessSlug.Trim(), cancellationToken).ConfigureAwait(false);
            if (business is null)
            {
                errors.Add(nameof(AdCampaignInput.AdvertiserBusinessSlug), ErrorMessages.NoExisteUnNegocioConEseSlug);
            }
            else
            {
                advertiserId = business.Id;
            }
        }

        if (errors.HasErrors)
        {
            return Result<Guid>.Invalid(errors.Items);
        }

        AdCampaign ad;
        if (id is { } existingId)
        {
            ad = await _ads.FindAsync(existingId, cancellationToken).ConfigureAwait(false) ?? throw new InvalidOperationException(ErrorMessages.Format(ErrorMessages.NoExisteLaCampana, existingId));
        }
        else
        {
            ad = new AdCampaign();
            _ads.Add(ad);
        }

        ad.AdvertiserBusinessId = advertiserId;
        ad.AdvertiserName = input.AdvertiserName.Trim();
        ad.Title = input.Title.Trim();
        ad.Body = string.IsNullOrWhiteSpace(input.Body) ? null : input.Body.Trim();
        ad.TargetUrl = target!.ToString();
        ad.Slot = input.Slot;
        ad.DepartmentCode = string.IsNullOrWhiteSpace(input.DepartmentCode) ? null : input.DepartmentCode;
        ad.CategoryId = input.CategoryId;
        ad.StartsAt = ColombiaStartOfDayUtc(input.StartsOn!.Value);
        ad.EndsAt = ColombiaStartOfDayUtc(input.EndsOn!.Value.AddDays(1));

        if (input.PriceCop is > 0 && ad.OrderId is null)
        {
            var order = new BillingOrder
            {
                UserId = actor.UserId,
                BusinessId = advertiserId,
                Kind = OrderKind.Advertising,
                Description = $"Campaña publicitaria \"{ad.Title}\" — {ad.AdvertiserName}",
                AmountCop = input.PriceCop.Value,
                CreatedAt = _clock.UtcNow
            };
            _billing.AddOrder(order);
            ad.OrderId = order.Id;
            ad.PriceCop = input.PriceCop;
        }

        _audit.Record(actor, id is null ? "ad.create" : "ad.update", "AdCampaign", ad.Id, new { ad.Title });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(ad.Id);
    }

    /// <inheritdoc />
    public async Task<Result> UploadImageAsync(Actor actor, Guid id, ImageUpload upload, CancellationToken cancellationToken = default)
    {
        var ad = await _ads.FindAsync(id, cancellationToken).ConfigureAwait(false);
        if (ad is null)
        {
            return Result.NotFound();
        }

        if (upload.Length is <= 0 or > ImageSignature.MaxBytes)
        {
            return Result.Invalid(ErrorMessages.LaImagenDebePesarEntre1ByteY, "File");
        }

        await using var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        var type = ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (type is null || buffer.Length > ImageSignature.MaxBytes)
        {
            return Result.Invalid(ErrorMessages.FormatoNoPermitidoUsaJPEGPNGOWebP, "File");
        }

        buffer.Position = 0;
        var key = await _storage.SaveAsync(buffer, "ads", type.Value.Extension, cancellationToken).ConfigureAwait(false);
        var previous = ad.ImageKey;
        ad.ImageKey = key;
        _audit.Record(actor, "ad.image", "AdCampaign", ad.Id);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        if (previous is not null)
        {
            await _storage.DeleteAsync(previous, cancellationToken).ConfigureAwait(false);
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> SetStatusAsync(Actor actor, Guid id, AdStatus status, CancellationToken cancellationToken = default)
    {
        var ad = await _ads.FindAsync(id, cancellationToken).ConfigureAwait(false);
        if (ad is null || !Enum.IsDefined(status))
        {
            return Result.NotFound();
        }

        if (status == AdStatus.Active)
        {
            if (ad.Order is { Status: not OrderStatus.Paid })
            {
                return Result.Invalid(ErrorMessages.LaOrdenDeCobroDeLaCampanaDebe);
            }

            if (ad.EndsAt <= _clock.UtcNow)
            {
                return Result.Invalid(ErrorMessages.LaVigenciaDeLaCampanaYaTermino);
            }
        }

        ad.Status = status;
        _audit.Record(actor, "ad.status", "AdCampaign", ad.Id, new { status });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<AdDto?> ServeAsync(AdContext context, CancellationToken cancellationToken = default)
    {
        var ad = await _ads.PickAsync(context, _clock.UtcNow, cancellationToken).ConfigureAwait(false);
        if (ad is null)
        {
            return null;
        }

        await _ads.IncrementImpressionsAsync(ad.Id, cancellationToken).ConfigureAwait(false);
        return new AdDto(ad.Id, ad.AdvertiserName, ad.Title, ad.Body, StoragePaths.Url(_storage, ad.ImageKey), ad.Slot);
    }

    /// <inheritdoc />
    public Task<string?> ClickAsync(Guid id, CancellationToken cancellationToken = default) =>
        _ads.RegisterClickAsync(id, _clock.UtcNow, cancellationToken);

    private static DateTime ColombiaStartOfDayUtc(DateOnly date) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), Domain.Businesses.OpeningHours.ColombiaTimeZone);
}
