using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Monetization;

namespace LocalBusinessDirectory.Application.Monetization;

public sealed class AdCampaignInput
{
    [Display(Name = "Negocio anunciante (slug, opcional)")]
    [StringLength(120)]
    public string? AdvertiserBusinessSlug { get; set; }

    [Required(ErrorMessage = "Ingresa el nombre del anunciante.")]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Anunciante")]
    public string AdvertiserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el título.")]
    [StringLength(80, MinimumLength = 3)]
    [Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Texto")]
    public string? Body { get; set; }

    [Required(ErrorMessage = "Ingresa la URL de destino.")]
    [StringLength(300)]
    [Display(Name = "URL de destino (https)")]
    public string TargetUrl { get; set; } = string.Empty;

    [Display(Name = "Espacio")]
    public AdSlot Slot { get; set; } = AdSlot.SearchResults;

    [Display(Name = "Departamento (opcional)")]
    public string? DepartmentCode { get; set; }

    [Display(Name = "Categoría (opcional)")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Indica la fecha de inicio.")]
    [Display(Name = "Inicio")]
    public DateOnly? StartsOn { get; set; }

    [Required(ErrorMessage = "Indica la fecha final.")]
    [Display(Name = "Fin")]
    public DateOnly? EndsOn { get; set; }

    [Range(0, 1_000_000_000)]
    [Display(Name = "Valor (COP, opcional: genera orden de cobro)")]
    public long? PriceCop { get; set; }
}

public sealed record AdCampaignRow(Guid Id, string AdvertiserName, string Title, AdSlot Slot, AdStatus Status, DateTime StartsAt, DateTime EndsAt, long Impressions, long Clicks, string? OrderNumber, OrderStatus? OrderStatus, string? ImageUrl)
{
    public double ClickThroughRate => Impressions == 0 ? 0 : Clicks / (double)Impressions;
}

public sealed record AdDto(Guid Id, string AdvertiserName, string Title, string? Body, string? ImageUrl, AdSlot Slot);

public sealed record AdContext(AdSlot Slot, string? DepartmentCode, IReadOnlyList<int>? CategoryIds);

public interface IAdRepository : IRepository<AdCampaign>
{
    Task<AdCampaign?> FindAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdCampaignRow>> ListAsync(CancellationToken cancellationToken = default);
    Task<AdCampaign?> PickAsync(AdContext context, DateTime utcNow, CancellationToken cancellationToken = default);
    Task IncrementImpressionsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<string?> RegisterClickAsync(Guid id, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<int> EndExpiredAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}

public interface IAdvertisingService
{
    Task<IReadOnlyList<AdCampaignRow>> ListAsync(CancellationToken cancellationToken = default);
    Task<AdCampaignInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<Guid>> SaveAsync(Actor actor, Guid? id, AdCampaignInput input, CancellationToken cancellationToken = default);
    Task<Result> UploadImageAsync(Actor actor, Guid id, ImageUpload upload, CancellationToken cancellationToken = default);
    Task<Result> SetStatusAsync(Actor actor, Guid id, AdStatus status, CancellationToken cancellationToken = default);
    Task<AdDto?> ServeAsync(AdContext context, CancellationToken cancellationToken = default);
    Task<string?> ClickAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class AdvertisingService(
    IAdRepository ads,
    IBusinessRepository businesses,
    IBillingRepository billing,
    IFileStorage storage,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdvertisingService
{
    public async Task<IReadOnlyList<AdCampaignRow>> ListAsync(CancellationToken cancellationToken = default) =>
        (await ads.ListAsync(cancellationToken)).Select(r => r with { ImageUrl = StoragePaths.Url(storage, r.ImageUrl) }).ToList();

    public async Task<AdCampaignInput?> GetForEditAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ad = await ads.FindAsync(id, cancellationToken);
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

    public async Task<Result<Guid>> SaveAsync(Actor actor, Guid? id, AdCampaignInput input, CancellationToken cancellationToken = default)
    {
        var errors = new ValidationErrors();
        errors.AddIf(!Enum.IsDefined(input.Slot), nameof(AdCampaignInput.Slot), "Espacio inválido.");
        errors.AddIf(input.StartsOn is null || input.EndsOn is null, nameof(AdCampaignInput.EndsOn), "Indica la vigencia.");
        errors.AddIf(input.StartsOn > input.EndsOn, nameof(AdCampaignInput.EndsOn), "La fecha final debe ser posterior a la inicial.");
        var targetOk = Uri.TryCreate(input.TargetUrl?.Trim(), UriKind.Absolute, out var target) && target.Scheme == Uri.UriSchemeHttps;
        errors.AddIf(!targetOk, nameof(AdCampaignInput.TargetUrl), "La URL de destino debe comenzar con https://");

        Guid? advertiserId = null;
        if (!string.IsNullOrWhiteSpace(input.AdvertiserBusinessSlug))
        {
            var business = await businesses.FindBySlugAsync(input.AdvertiserBusinessSlug.Trim(), cancellationToken);
            if (business is null)
            {
                errors.Add(nameof(AdCampaignInput.AdvertiserBusinessSlug), "No existe un negocio con ese slug.");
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
            ad = await ads.FindAsync(existingId, cancellationToken) ?? throw new InvalidOperationException();
        }
        else
        {
            ad = new AdCampaign();
            ads.Add(ad);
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
                CreatedAt = clock.UtcNow
            };
            billing.AddOrder(order);
            ad.OrderId = order.Id;
            ad.PriceCop = input.PriceCop;
        }

        audit.Record(actor, id is null ? "ad.create" : "ad.update", "AdCampaign", ad.Id, new { ad.Title });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(ad.Id);
    }

    public async Task<Result> UploadImageAsync(Actor actor, Guid id, ImageUpload upload, CancellationToken cancellationToken = default)
    {
        var ad = await ads.FindAsync(id, cancellationToken);
        if (ad is null)
        {
            return Result.NotFound();
        }

        if (upload.Length is <= 0 or > ImageSignature.MaxBytes)
        {
            return Result.Invalid("La imagen debe pesar entre 1 byte y 5 MB.", "File");
        }

        await using var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, cancellationToken);
        var type = ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (type is null || buffer.Length > ImageSignature.MaxBytes)
        {
            return Result.Invalid("Formato no permitido. Usa JPEG, PNG o WebP de máximo 5 MB.", "File");
        }

        buffer.Position = 0;
        var key = await storage.SaveAsync(buffer, "ads", type.Value.Extension, cancellationToken);
        var previous = ad.ImageKey;
        ad.ImageKey = key;
        audit.Record(actor, "ad.image", "AdCampaign", ad.Id);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (previous is not null)
        {
            await storage.DeleteAsync(previous, cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> SetStatusAsync(Actor actor, Guid id, AdStatus status, CancellationToken cancellationToken = default)
    {
        var ad = await ads.FindAsync(id, cancellationToken);
        if (ad is null || !Enum.IsDefined(status))
        {
            return Result.NotFound();
        }

        if (status == AdStatus.Active)
        {
            if (ad.Order is { Status: not OrderStatus.Paid })
            {
                return Result.Invalid("La orden de cobro de la campaña debe estar pagada antes de activarla.");
            }

            if (ad.EndsAt <= clock.UtcNow)
            {
                return Result.Invalid("La vigencia de la campaña ya terminó.");
            }
        }

        ad.Status = status;
        audit.Record(actor, "ad.status", "AdCampaign", ad.Id, new { status });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<AdDto?> ServeAsync(AdContext context, CancellationToken cancellationToken = default)
    {
        var ad = await ads.PickAsync(context, clock.UtcNow, cancellationToken);
        if (ad is null)
        {
            return null;
        }

        await ads.IncrementImpressionsAsync(ad.Id, cancellationToken);
        return new AdDto(ad.Id, ad.AdvertiserName, ad.Title, ad.Body, StoragePaths.Url(storage, ad.ImageKey), ad.Slot);
    }

    public Task<string?> ClickAsync(Guid id, CancellationToken cancellationToken = default) =>
        ads.RegisterClickAsync(id, clock.UtcNow, cancellationToken);

    private static DateTime ColombiaStartOfDayUtc(DateOnly date) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), Domain.Businesses.OpeningHours.ColombiaTimeZone);
}
