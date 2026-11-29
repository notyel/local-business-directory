using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.Application.Businesses;

public sealed record ImageDto(Guid Id, ImageKind Kind, string Url, string? Caption, int SortOrder, long SizeBytes)
{
    /// <summary>Autoría y licencia (fotos de terceros importadas de un banco libre).</summary>
    public string? Credit { get; init; }
    public string? SourceUrl { get; init; }
}

public sealed record GalleryDto(Guid BusinessId, string BusinessName, string Slug, ImageDto? Logo, ImageDto? Cover, IReadOnlyList<ImageDto> Gallery, int MaxGalleryPhotos, string PlanName)
{
    /// <summary>Plantilla que se ve en la ficha (la elegida, o la básica si el plan ya no la incluye).</summary>
    public GalleryLayout Layout { get; init; } = GalleryLayout.Grid;
    public IReadOnlyList<GalleryLayout> AvailableLayouts { get; init; } = [GalleryLayout.Grid];

    /// <summary>Lugar de interés: galería editorial sin plan y con búsqueda de fotos libres.</summary>
    public bool IsPlace { get; init; }
}

public sealed record ImageUpload(Stream Content, long Length, string? Caption);

/// <summary>Detección del tipo real de imagen por su firma (magic bytes).</summary>
public static class ImageSignature
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public static (string ContentType, string Extension)? Detect(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return ("image/jpeg", ".jpg");
        }

        if (header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return ("image/png", ".png");
        }

        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
        {
            return ("image/webp", ".webp");
        }

        return null;
    }
}

public interface IGalleryService
{
    Task<Result<GalleryDto>> GetAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);
    Task<Result> UploadAsync(Actor actor, Guid businessId, ImageKind kind, ImageUpload upload, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Actor actor, Guid businessId, Guid imageId, CancellationToken cancellationToken = default);
    Task<Result> UpdateAsync(Actor actor, Guid businessId, Guid imageId, string? caption, int sortOrder, CancellationToken cancellationToken = default);
    Task<Result> SetLayoutAsync(Actor actor, Guid businessId, GalleryLayout layout, CancellationToken cancellationToken = default);
    Task<Result> UploadServiceImageAsync(Actor actor, Guid businessId, Guid serviceId, ImageUpload upload, CancellationToken cancellationToken = default);
    Task<Result> DeleteServiceImageAsync(Actor actor, Guid businessId, Guid serviceId, Guid imageId, CancellationToken cancellationToken = default);

    /// <summary>Busca fotos con licencia libre para un lugar de interés (por nombre y por cercanía).</summary>
    Task<Result<FreePhotoSearchResult>> SearchFreePhotosAsync(Actor actor, Guid businessId, string? query, CancellationToken cancellationToken = default);

    /// <summary>Descarga a la galería del lugar las fotos libres elegidas, con su autoría, licencia y enlace de origen.</summary>
    Task<Result<FreePhotoImportResult>> ImportFreePhotosAsync(Actor actor, Guid businessId, IReadOnlyCollection<string> photoIds, CancellationToken cancellationToken = default);
}

public sealed class GalleryService(
    IBusinessRepository businesses,
    IFileStorage storage,
    IPlanLimitService planLimits,
    IFreePhotoSource freePhotos,
    IUnitOfWork unitOfWork,
    IClock clock) : IGalleryService
{
    public async Task<Result<GalleryDto>> GetAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithImagesAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<GalleryDto>.NotFound();
        }

        var limits = (await planLimits.GetForBusinessAsync(businessId, cancellationToken)).ForListing(business.Kind);
        ImageDto Map(BusinessImage i) => new(i.Id, i.Kind, storage.GetPublicUrl(i.StorageKey), i.Caption, i.SortOrder, i.SizeBytes)
        {
            Credit = i.Credit,
            SourceUrl = i.SourceUrl
        };
        var logo = business.Images.FirstOrDefault(i => i.Kind == ImageKind.Logo);
        var cover = business.Images.FirstOrDefault(i => i.Kind == ImageKind.Cover);
        return Result.Success(new GalleryDto(business.Id, business.Name, business.Slug,
            logo is null ? null : Map(logo),
            cover is null ? null : Map(cover),
            business.Images.Where(i => i.Kind == ImageKind.Gallery).OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt).Select(Map).ToList(),
            limits.MaxGalleryPhotos, limits.PlanName)
        {
            Layout = GalleryLayouts.Effective(business.GalleryLayout, limits.GalleryLayouts),
            AvailableLayouts = GalleryLayouts.Available(limits.GalleryLayouts),
            IsPlace = business.Kind == ListingKind.Place
        });
    }

    public async Task<Result> SetLayoutAsync(Actor actor, Guid businessId, GalleryLayout layout, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var limits = (await planLimits.GetForBusinessAsync(businessId, cancellationToken)).ForListing(business.Kind);
        if (!GalleryLayouts.Available(limits.GalleryLayouts).Contains(layout))
        {
            return Result.Invalid($"La plantilla {GalleryLayouts.Name(layout)} no está incluida en tu plan {limits.PlanName}. Mejora tu plan para usarla.");
        }

        business.GalleryLayout = layout;
        business.UpdatedAt = clock.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UploadServiceImageAsync(Actor actor, Guid businessId, Guid serviceId, ImageUpload upload, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithServicesAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var service = business.Services.FirstOrDefault(s => s.Id == serviceId);
        if (service is null)
        {
            return Result.NotFound();
        }

        var limits = await planLimits.GetForBusinessAsync(businessId, cancellationToken);
        if (limits.MaxProductImages <= 0)
        {
            return Result.Invalid("Las fotos de productos y servicios están disponibles en los planes de pago.", "File");
        }

        if (service.Images.Count >= limits.MaxProductImages)
        {
            return Result.Invalid($"Tu plan {limits.PlanName} permite {(limits.MaxProductImages == 1 ? "1 foto" : $"hasta {limits.MaxProductImages} fotos")} por producto o servicio.", "File");
        }

        var (buffer, type, error) = await ReadImageAsync(upload, cancellationToken);
        if (error is not null)
        {
            return Result.Invalid(error, "File");
        }

        await using (buffer)
        {
            var key = await storage.SaveAsync(buffer!, $"businesses/{business.Id:N}/services", type!.Value.Extension, cancellationToken);
            service.Images.Add(new OfferingImage
            {
                OfferingId = service.Id,
                BusinessId = business.Id,
                StorageKey = key,
                ContentType = type.Value.ContentType,
                SizeBytes = buffer!.Length,
                SortOrder = service.Images.Count,
                CreatedAt = clock.UtcNow
            });
            business.UpdatedAt = clock.UtcNow;
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                await storage.DeleteAsync(key, CancellationToken.None);
                throw;
            }
        }

        return Result.Success();
    }

    public async Task<Result> DeleteServiceImageAsync(Actor actor, Guid businessId, Guid serviceId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithServicesAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var service = business.Services.FirstOrDefault(s => s.Id == serviceId);
        var image = service?.Images.FirstOrDefault(i => i.Id == imageId);
        if (service is null || image is null)
        {
            return Result.NotFound();
        }

        service.Images.Remove(image);
        business.UpdatedAt = clock.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await storage.DeleteAsync(image.StorageKey, cancellationToken);
        return Result.Success();
    }

    public async Task<Result<FreePhotoSearchResult>> SearchFreePhotosAsync(Actor actor, Guid businessId, string? query, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithImagesAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business) || business.Kind != ListingKind.Place)
        {
            return Result<FreePhotoSearchResult>.NotFound();
        }

        // Por defecto: nombre + municipio, para no confundir lugares homónimos de otras ciudades ("Torre del Reloj").
        var text = string.IsNullOrWhiteSpace(query) ? $"{business.Name} {business.Municipality?.Name}".Trim() : query.Trim();
        if (text.Length > 120)
        {
            text = text[..120];
        }

        // Sin texto propio también se buscan fotos tomadas junto al lugar (coordenadas de la ficha).
        var nearby = string.IsNullOrWhiteSpace(query);
        IReadOnlyList<FreePhotoCandidate> found;
        try
        {
            found = await freePhotos.SearchAsync(text, nearby ? business.Location.Y : null, nearby ? business.Location.X : null, 40, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return Result.Success(new FreePhotoSearchResult(text, [], "No fue posible consultar el banco de fotos libres. Intenta de nuevo en unos minutos."));
        }

        var imported = business.Images.Where(i => i.SourceUrl is not null).Select(i => i.SourceUrl!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var candidates = found.Where(c => c.IsLicenseAllowed && !imported.Contains(c.SourcePageUrl)).ToList();
        return Result.Success(new FreePhotoSearchResult(text, candidates));
    }

    public async Task<Result<FreePhotoImportResult>> ImportFreePhotosAsync(Actor actor, Guid businessId, IReadOnlyCollection<string> photoIds, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithImagesAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business) || business.Kind != ListingKind.Place)
        {
            return Result<FreePhotoImportResult>.NotFound();
        }

        var ids = photoIds.Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (ids.Count == 0)
        {
            return Result<FreePhotoImportResult>.Invalid("Elige al menos una foto para agregar.");
        }

        if (ids.Count > FreePhotoText.MaxImportPerRequest)
        {
            return Result<FreePhotoImportResult>.Invalid($"Puedes agregar hasta {FreePhotoText.MaxImportPerRequest} fotos a la vez.");
        }

        var limits = (await planLimits.GetForBusinessAsync(businessId, cancellationToken)).ForListing(business.Kind);
        var count = business.Images.Count(i => i.Kind == ImageKind.Gallery);
        if (count + ids.Count > limits.MaxGalleryPhotos)
        {
            return Result<FreePhotoImportResult>.Invalid($"La galería admite hasta {limits.MaxGalleryPhotos} fotos; quedan {Math.Max(0, limits.MaxGalleryPhotos - count)} espacios.");
        }

        // Autor, licencia y URL se consultan de nuevo en el banco: nunca se toman del formulario.
        IReadOnlyDictionary<string, FreePhotoCandidate> current;
        try
        {
            current = (await freePhotos.GetManyAsync(ids, cancellationToken)).ToDictionary(c => c.Id, StringComparer.Ordinal);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return Result<FreePhotoImportResult>.Invalid("No fue posible consultar el banco de fotos libres. Intenta de nuevo en unos minutos.");
        }

        var imported = business.Images.Where(i => i.SourceUrl is not null).Select(i => i.SourceUrl!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var skipped = new List<string>();
        var saved = new List<string>();
        foreach (var id in ids)
        {
            var candidate = current.GetValueOrDefault(id);
            var label = FreePhotoText.CaptionFromTitle(id);
            if (candidate is null || !candidate.IsLicenseAllowed)
            {
                skipped.Add($"{label}: no está disponible o su licencia no permite publicarla.");
                continue;
            }

            if (imported.Contains(candidate.SourcePageUrl))
            {
                skipped.Add($"{label}: ya está en la galería.");
                continue;
            }

            await using var buffer = new MemoryStream();
            try
            {
                await using var download = await freePhotos.DownloadAsync(candidate, cancellationToken);
                if (download is null)
                {
                    skipped.Add($"{label}: no se pudo descargar.");
                    continue;
                }

                await CopyLimitedAsync(download, buffer, ImageSignature.MaxBytes, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidDataException)
            {
                skipped.Add($"{label}: no se pudo descargar o supera 5 MB.");
                continue;
            }

            var type = ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
            if (type is null)
            {
                skipped.Add($"{label}: formato no permitido.");
                continue;
            }

            buffer.Position = 0;
            var key = await storage.SaveAsync(buffer, $"businesses/{business.Id:N}", type.Value.Extension, cancellationToken);
            saved.Add(key);
            business.Images.Add(new BusinessImage
            {
                BusinessId = business.Id,
                Kind = ImageKind.Gallery,
                StorageKey = key,
                ContentType = type.Value.ContentType,
                SizeBytes = buffer.Length,
                Caption = candidate.Caption.Length == 0 ? null : candidate.Caption,
                Credit = candidate.Credit,
                SourceUrl = candidate.SourcePageUrl.Length > BusinessImage.MaxSourceUrlLength ? null : candidate.SourcePageUrl,
                SortOrder = count++,
                CreatedAt = clock.UtcNow
            });
            imported.Add(candidate.SourcePageUrl);
        }

        if (saved.Count > 0)
        {
            business.UpdatedAt = clock.UtcNow;
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                foreach (var key in saved)
                {
                    await storage.DeleteAsync(key, CancellationToken.None);
                }

                throw;
            }
        }

        return Result.Success(new FreePhotoImportResult(saved.Count, skipped));
    }

    private static async Task CopyLimitedAsync(Stream source, Stream destination, long maxBytes, CancellationToken cancellationToken)
    {
        var chunk = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                throw new InvalidDataException("La imagen supera el tamaño permitido.");
            }

            await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }
    }

    /// <summary>Lee la subida completa y valida tamaño y firma real antes de escribir en el almacenamiento.</summary>
    private static async Task<(MemoryStream? Buffer, (string ContentType, string Extension)? Type, string? Error)> ReadImageAsync(ImageUpload upload, CancellationToken cancellationToken)
    {
        if (upload.Length <= 0)
        {
            return (null, null, "Selecciona un archivo.");
        }

        if (upload.Length > ImageSignature.MaxBytes)
        {
            return (null, null, "La imagen no puede superar 5 MB.");
        }

        var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, cancellationToken);
        var type = buffer.Length > ImageSignature.MaxBytes ? null : ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (type is null)
        {
            var error = buffer.Length > ImageSignature.MaxBytes ? "La imagen no puede superar 5 MB." : "Formato no permitido. Usa imágenes JPEG, PNG o WebP.";
            await buffer.DisposeAsync();
            return (null, null, error);
        }

        buffer.Position = 0;
        return (buffer, type, null);
    }

    public async Task<Result> UploadAsync(Actor actor, Guid businessId, ImageKind kind, ImageUpload upload, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(kind))
        {
            return Result.Invalid("Tipo de imagen inválido.");
        }

        var business = await businesses.FindWithImagesAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        if (upload.Length <= 0)
        {
            return Result.Invalid("Selecciona un archivo.", "File");
        }

        if (upload.Length > ImageSignature.MaxBytes)
        {
            return Result.Invalid("La imagen no puede superar 5 MB.", "File");
        }

        var caption = string.IsNullOrWhiteSpace(upload.Caption) ? null : upload.Caption.Trim();
        if (caption?.Length > 150)
        {
            return Result.Invalid("La leyenda no puede superar 150 caracteres.", "Caption");
        }

        if (kind == ImageKind.Gallery)
        {
            var limits = (await planLimits.GetForBusinessAsync(businessId, cancellationToken)).ForListing(business.Kind);
            if (business.Images.Count(i => i.Kind == ImageKind.Gallery) >= limits.MaxGalleryPhotos)
            {
                return Result.Invalid($"Tu plan {limits.PlanName} permite hasta {limits.MaxGalleryPhotos} fotos. Mejora tu plan para agregar más.", "File");
            }
        }

        await using var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length > ImageSignature.MaxBytes)
        {
            return Result.Invalid("La imagen no puede superar 5 MB.", "File");
        }

        var type = ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (type is null)
        {
            return Result.Invalid("Formato no permitido. Usa imágenes JPEG, PNG o WebP.", "File");
        }

        buffer.Position = 0;
        var key = await storage.SaveAsync(buffer, $"businesses/{business.Id:N}", type.Value.Extension, cancellationToken);

        var oldKeys = new List<string>();
        if (kind is ImageKind.Logo or ImageKind.Cover)
        {
            foreach (var previous in business.Images.Where(i => i.Kind == kind).ToList())
            {
                oldKeys.Add(previous.StorageKey);
                business.Images.Remove(previous);
            }
        }

        business.Images.Add(new BusinessImage
        {
            BusinessId = business.Id,
            Kind = kind,
            StorageKey = key,
            ContentType = type.Value.ContentType,
            SizeBytes = buffer.Length,
            Caption = caption,
            SortOrder = kind == ImageKind.Gallery ? business.Images.Count(i => i.Kind == ImageKind.Gallery) : 0,
            CreatedAt = clock.UtcNow
        });

        if (kind == ImageKind.Logo)
        {
            business.LogoKey = key;
        }
        else if (kind == ImageKind.Cover)
        {
            business.CoverKey = key;
        }

        business.UpdatedAt = clock.UtcNow;
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        foreach (var oldKey in oldKeys)
        {
            await storage.DeleteAsync(oldKey, cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Actor actor, Guid businessId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithImagesAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var image = business.Images.FirstOrDefault(i => i.Id == imageId);
        if (image is null)
        {
            return Result.NotFound();
        }

        business.Images.Remove(image);
        if (image.Kind == ImageKind.Logo)
        {
            business.LogoKey = null;
        }
        else if (image.Kind == ImageKind.Cover)
        {
            business.CoverKey = null;
        }

        business.UpdatedAt = clock.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await storage.DeleteAsync(image.StorageKey, cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UpdateAsync(Actor actor, Guid businessId, Guid imageId, string? caption, int sortOrder, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindWithImagesAsync(businessId, cancellationToken);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var image = business.Images.FirstOrDefault(i => i.Id == imageId && i.Kind == ImageKind.Gallery);
        if (image is null)
        {
            return Result.NotFound();
        }

        var trimmed = string.IsNullOrWhiteSpace(caption) ? null : caption.Trim();
        if (trimmed?.Length > 150)
        {
            return Result.Invalid("La leyenda no puede superar 150 caracteres.", "Caption");
        }

        image.Caption = trimmed;
        image.SortOrder = Math.Clamp(sortOrder, 0, 1000);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
