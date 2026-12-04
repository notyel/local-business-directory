using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.Application.Businesses;

/// <summary>Imagen para mostrar.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Kind">Tipo.</param>
/// <param name="Url">Dirección.</param>
/// <param name="Caption">Leyenda.</param>
/// <param name="SortOrder">Posición en el orden.</param>
/// <param name="SizeBytes">Tamaño en bytes.</param>
public sealed record ImageDto(Guid Id, ImageKind Kind, string Url, string? Caption, int SortOrder, long SizeBytes)
{
    /// <summary>Autoría y licencia (fotos de terceros importadas de un banco libre).</summary>
    public string? Credit { get; init; }

    /// <summary>Dirección de origen.</summary>
    public string? SourceUrl { get; init; }
}

/// <summary>Galería de un negocio.</summary>
/// <param name="BusinessId">Identificador del negocio.</param>
/// <param name="BusinessName">Nombre del negocio.</param>
/// <param name="Slug">Slug de la dirección pública.</param>
/// <param name="Logo">Logo.</param>
/// <param name="Cover">Portada.</param>
/// <param name="Gallery">Fotos de la galería.</param>
/// <param name="MaxGalleryPhotos">Máximo de fotos en la galería.</param>
/// <param name="PlanName">Nombre del plan.</param>
public sealed record GalleryDto(Guid BusinessId, string BusinessName, string Slug, ImageDto? Logo, ImageDto? Cover, IReadOnlyList<ImageDto> Gallery, int MaxGalleryPhotos, string PlanName)
{
    /// <summary>Plantilla que se ve en la ficha (la elegida, o la básica si el plan ya no la incluye).</summary>
    public GalleryLayout Layout { get; init; } = GalleryLayout.Grid;

    /// <summary>Plantillas disponibles en el plan.</summary>
    public IReadOnlyList<GalleryLayout> AvailableLayouts { get; init; } = [GalleryLayout.Grid];

    /// <summary>Lugar de interés: galería editorial sin plan y con búsqueda de fotos libres.</summary>
    public bool IsPlace { get; init; }
}

/// <summary>Archivo de imagen recibido.</summary>
/// <param name="Content">Contenido.</param>
/// <param name="Length">Tamaño en bytes.</param>
/// <param name="Caption">Leyenda.</param>
public sealed record ImageUpload(Stream Content, long Length, string? Caption);

/// <summary>Detección del tipo real de imagen por su firma (magic bytes).</summary>
public static class ImageSignature
{
    /// <summary>Tamaño máximo en bytes.</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    /// <summary>Detecta el formato por los primeros bytes.</summary>
    /// <param name="header">Encabezado del archivo.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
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

/// <summary>Gestión de imágenes de los negocios.</summary>
public interface IGalleryService
{
    /// <summary>Obtiene la galería.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>GalleryDto</c>).</returns>
    Task<Result<GalleryDto>> GetAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Sube una imagen.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="kind">Tipo.</param>
    /// <param name="upload">Archivo recibido.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UploadAsync(Actor actor, Guid businessId, ImageKind kind, ImageUpload upload, CancellationToken cancellationToken = default);

    /// <summary>Elimina una imagen.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="imageId">Identificador de la imagen.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> DeleteAsync(Actor actor, Guid businessId, Guid imageId, CancellationToken cancellationToken = default);

    /// <summary>Actualiza una imagen.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="imageId">Identificador de la imagen.</param>
    /// <param name="caption">Leyenda.</param>
    /// <param name="sortOrder">Posición en el orden.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UpdateAsync(Actor actor, Guid businessId, Guid imageId, string? caption, int sortOrder, CancellationToken cancellationToken = default);

    /// <summary>Cambia la plantilla de la galería.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="layout">Plantilla.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SetLayoutAsync(Actor actor, Guid businessId, GalleryLayout layout, CancellationToken cancellationToken = default);

    /// <summary>Sube la foto de un producto.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="serviceId">Identificador del producto o servicio.</param>
    /// <param name="upload">Archivo recibido.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UploadServiceImageAsync(Actor actor, Guid businessId, Guid serviceId, ImageUpload upload, CancellationToken cancellationToken = default);

    /// <summary>Elimina la foto de un producto.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="serviceId">Identificador del producto o servicio.</param>
    /// <param name="imageId">Identificador de la imagen.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> DeleteServiceImageAsync(Actor actor, Guid businessId, Guid serviceId, Guid imageId, CancellationToken cancellationToken = default);

    /// <summary>Busca fotos con licencia libre para un lugar de interés (por nombre y por cercanía).</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="query">Consulta.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>FreePhotoSearchResult</c>).</returns>
    Task<Result<FreePhotoSearchResult>> SearchFreePhotosAsync(Actor actor, Guid businessId, string? query, CancellationToken cancellationToken = default);

    /// <summary>Descarga a la galería del lugar las fotos libres elegidas, con su autoría, licencia y enlace de origen.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="photoIds">Identificadores de las fotos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>FreePhotoImportResult</c>).</returns>
    Task<Result<FreePhotoImportResult>> ImportFreePhotosAsync(Actor actor, Guid businessId, IReadOnlyCollection<string> photoIds, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IGalleryService"/>.</summary>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="storage">Dependencia <see cref="IFileStorage"/>.</param>
/// <param name="planLimits">Dependencia <see cref="IPlanLimitService"/>.</param>
/// <param name="freePhotos">Dependencia <see cref="IFreePhotoSource"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class GalleryService(
    IBusinessRepository businesses,
    IFileStorage storage,
    IPlanLimitService planLimits,
    IFreePhotoSource freePhotos,
    IUnitOfWork unitOfWork,
    IClock clock) : IGalleryService
{
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IFileStorage _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    private readonly IPlanLimitService _planLimits = planLimits ?? throw new ArgumentNullException(nameof(planLimits));
    private readonly IFreePhotoSource _freePhotos = freePhotos ?? throw new ArgumentNullException(nameof(freePhotos));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public async Task<Result<GalleryDto>> GetAsync(Actor actor, Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithImagesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result<GalleryDto>.NotFound();
        }

        var limits = (await _planLimits.GetForBusinessAsync(businessId, cancellationToken).ConfigureAwait(false)).ForListing(business.Kind);
        ImageDto Map(BusinessImage i) => new(i.Id, i.Kind, _storage.GetPublicUrl(i.StorageKey), i.Caption, i.SortOrder, i.SizeBytes)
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

    /// <inheritdoc />
    public async Task<Result> SetLayoutAsync(Actor actor, Guid businessId, GalleryLayout layout, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var limits = (await _planLimits.GetForBusinessAsync(businessId, cancellationToken).ConfigureAwait(false)).ForListing(business.Kind);
        if (!GalleryLayouts.Available(limits.GalleryLayouts).Contains(layout))
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.LaPlantillaNoEstaIncluidaEnTuPlan, GalleryLayouts.Name(layout), limits.PlanName));
        }

        business.GalleryLayout = layout;
        business.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> UploadServiceImageAsync(Actor actor, Guid businessId, Guid serviceId, ImageUpload upload, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        var service = business.Services.FirstOrDefault(s => s.Id == serviceId);
        if (service is null)
        {
            return Result.NotFound();
        }

        var limits = await _planLimits.GetForBusinessAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (limits.MaxProductImages <= 0)
        {
            return Result.Invalid(ErrorMessages.LasFotosDeProductosYServiciosEstanDisponibles, "File");
        }

        if (service.Images.Count >= limits.MaxProductImages)
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.TuPlanPermitePorProductoOServicio, limits.PlanName, limits.MaxProductImages == 1 ? "1 foto" : $"hasta {limits.MaxProductImages} fotos"), "File");
        }

        var (buffer, type, error) = await ReadImageAsync(upload, cancellationToken).ConfigureAwait(false);
        if (error is not null)
        {
            return Result.Invalid(error, "File");
        }

        await using (buffer)
        {
            var key = await _storage.SaveAsync(buffer!, $"businesses/{business.Id:N}/services", type!.Value.Extension, cancellationToken).ConfigureAwait(false);
            service.Images.Add(new OfferingImage
            {
                OfferingId = service.Id,
                BusinessId = business.Id,
                StorageKey = key,
                ContentType = type.Value.ContentType,
                SizeBytes = buffer!.Length,
                SortOrder = service.Images.Count,
                CreatedAt = _clock.UtcNow
            });
            business.UpdatedAt = _clock.UtcNow;
            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await _storage.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false);
                throw;
            }
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> DeleteServiceImageAsync(Actor actor, Guid businessId, Guid serviceId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithServicesAsync(businessId, cancellationToken).ConfigureAwait(false);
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
        business.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _storage.DeleteAsync(image.StorageKey, cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<FreePhotoSearchResult>> SearchFreePhotosAsync(Actor actor, Guid businessId, string? query, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithImagesAsync(businessId, cancellationToken).ConfigureAwait(false);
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
            found = await _freePhotos.SearchAsync(text, nearby ? business.Location.Y : null, nearby ? business.Location.X : null, 40, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return Result.Success(new FreePhotoSearchResult(text, [], "No fue posible consultar el banco de fotos libres. Intenta de nuevo en unos minutos."));
        }

        var imported = business.Images.Where(i => i.SourceUrl is not null).Select(i => i.SourceUrl!).ToHashSet(StringComparer.Ordinal);
        var candidates = found.Where(c => c.IsLicenseAllowed && !imported.Contains(c.SourcePageUrl)).ToList();
        return Result.Success(new FreePhotoSearchResult(text, candidates));
    }

    /// <inheritdoc />
    public async Task<Result<FreePhotoImportResult>> ImportFreePhotosAsync(Actor actor, Guid businessId, IReadOnlyCollection<string> photoIds, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithImagesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business) || business.Kind != ListingKind.Place)
        {
            return Result<FreePhotoImportResult>.NotFound();
        }

        var ids = photoIds.Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (ids.Count == 0)
        {
            return Result<FreePhotoImportResult>.Invalid(ErrorMessages.EligeAlMenosUnaFotoParaAgregar);
        }

        if (ids.Count > FreePhotoText.MaxImportPerRequest)
        {
            return Result<FreePhotoImportResult>.Invalid(ErrorMessages.Format(ErrorMessages.PuedesAgregarHastaFotosALaVez, FreePhotoText.MaxImportPerRequest));
        }

        var limits = (await _planLimits.GetForBusinessAsync(businessId, cancellationToken).ConfigureAwait(false)).ForListing(business.Kind);
        var count = business.Images.Count(i => i.Kind == ImageKind.Gallery);
        if (count + ids.Count > limits.MaxGalleryPhotos)
        {
            return Result<FreePhotoImportResult>.Invalid(ErrorMessages.Format(ErrorMessages.LaGaleriaAdmiteHastaFotosQuedanEspacios, limits.MaxGalleryPhotos, Math.Max(0, limits.MaxGalleryPhotos - count)));
        }

        // Autor, licencia y URL se consultan de nuevo en el banco: nunca se toman del formulario.
        IReadOnlyDictionary<string, FreePhotoCandidate> current;
        try
        {
            current = (await _freePhotos.GetManyAsync(ids, cancellationToken).ConfigureAwait(false)).ToDictionary(c => c.Id, StringComparer.Ordinal);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return Result<FreePhotoImportResult>.Invalid(ErrorMessages.NoFuePosibleConsultarElBancoDeFotos);
        }

        var imported = business.Images.Where(i => i.SourceUrl is not null).Select(i => i.SourceUrl!).ToHashSet(StringComparer.Ordinal);
        var skipped = new List<string>();
        var saved = new List<string>();
        foreach (var id in ids)
        {
            var candidate = current.GetValueOrDefault(id);
            var label = FreePhotoText.CaptionFromTitle(id);
            if (candidate is null || !candidate.IsLicenseAllowed)
            {
                skipped.Add(ErrorMessages.Format(ErrorMessages.NoEstaDisponibleOSuLicenciaNoPermite, label));
                continue;
            }

            if (imported.Contains(candidate.SourcePageUrl))
            {
                skipped.Add(ErrorMessages.Format(ErrorMessages.YaEstaEnLaGaleria, label));
                continue;
            }

            await using var buffer = new MemoryStream();
            try
            {
                await using var download = await _freePhotos.DownloadAsync(candidate, cancellationToken).ConfigureAwait(false);
                if (download is null)
                {
                    skipped.Add(ErrorMessages.Format(ErrorMessages.NoSePudoDescargar, label));
                    continue;
                }

                await CopyLimitedAsync(download, buffer, ImageSignature.MaxBytes, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidDataException)
            {
                skipped.Add(ErrorMessages.Format(ErrorMessages.NoSePudoDescargarOSupera5MB, label));
                continue;
            }

            var type = ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
            if (type is null)
            {
                skipped.Add(ErrorMessages.Format(ErrorMessages.FormatoNoPermitido, label));
                continue;
            }

            buffer.Position = 0;
            var key = await _storage.SaveAsync(buffer, $"businesses/{business.Id:N}", type.Value.Extension, cancellationToken).ConfigureAwait(false);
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
                CreatedAt = _clock.UtcNow
            });
            imported.Add(candidate.SourcePageUrl);
        }

        if (saved.Count > 0)
        {
            business.UpdatedAt = _clock.UtcNow;
            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                foreach (var key in saved)
                {
                    await _storage.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false);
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
        while ((read = await source.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                throw new InvalidDataException(ErrorMessages.LaImagenSuperaElTamanoPermitido);
            }

            await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Lee la subida completa y valida tamaño y firma real antes de escribir en el almacenamiento.</summary>
    private static async Task<(MemoryStream? Buffer, (string ContentType, string Extension)? Type, string? Error)> ReadImageAsync(ImageUpload upload, CancellationToken cancellationToken)
    {
        if (upload.Length <= 0)
        {
            return (null, null, ErrorMessages.SeleccionaUnArchivo);
        }

        if (upload.Length > ImageSignature.MaxBytes)
        {
            return (null, null, ErrorMessages.LaImagenNoPuedeSuperar5MB);
        }

        var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        var type = buffer.Length > ImageSignature.MaxBytes ? null : ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (type is null)
        {
            var error = buffer.Length > ImageSignature.MaxBytes ? "La imagen no puede superar 5 MB." : "Formato no permitido. Usa imágenes JPEG, PNG o WebP.";
            await buffer.DisposeAsync().ConfigureAwait(false);
            return (null, null, error);
        }

        buffer.Position = 0;
        return (buffer, type, null);
    }

    /// <inheritdoc />
    public async Task<Result> UploadAsync(Actor actor, Guid businessId, ImageKind kind, ImageUpload upload, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(kind))
        {
            return Result.Invalid(ErrorMessages.TipoDeImagenInvalido);
        }

        var business = await _businesses.FindWithImagesAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || !BusinessService.CanManage(actor, business))
        {
            return Result.NotFound();
        }

        if (upload.Length <= 0)
        {
            return Result.Invalid(ErrorMessages.SeleccionaUnArchivo, "File");
        }

        if (upload.Length > ImageSignature.MaxBytes)
        {
            return Result.Invalid(ErrorMessages.LaImagenNoPuedeSuperar5MB, "File");
        }

        var caption = string.IsNullOrWhiteSpace(upload.Caption) ? null : upload.Caption.Trim();
        if (caption?.Length > 150)
        {
            return Result.Invalid(ErrorMessages.LaLeyendaNoPuedeSuperar150Caracteres, "Caption");
        }

        if (kind == ImageKind.Gallery)
        {
            var limits = (await _planLimits.GetForBusinessAsync(businessId, cancellationToken).ConfigureAwait(false)).ForListing(business.Kind);
            if (business.Images.Count(i => i.Kind == ImageKind.Gallery) >= limits.MaxGalleryPhotos)
            {
                return Result.Invalid(ErrorMessages.Format(ErrorMessages.TuPlanPermiteHastaFotosMejoraTuPlan, limits.PlanName, limits.MaxGalleryPhotos), "File");
            }
        }

        await using var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        if (buffer.Length > ImageSignature.MaxBytes)
        {
            return Result.Invalid(ErrorMessages.LaImagenNoPuedeSuperar5MB, "File");
        }

        var type = ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (type is null)
        {
            return Result.Invalid(ErrorMessages.FormatoNoPermitidoUsaImagenesJPEGPNGO, "File");
        }

        buffer.Position = 0;
        var key = await _storage.SaveAsync(buffer, $"businesses/{business.Id:N}", type.Value.Extension, cancellationToken).ConfigureAwait(false);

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
            CreatedAt = _clock.UtcNow
        });

        if (kind == ImageKind.Logo)
        {
            business.LogoKey = key;
        }
        else if (kind == ImageKind.Cover)
        {
            business.CoverKey = key;
        }

        business.UpdatedAt = _clock.UtcNow;
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await _storage.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false);
            throw;
        }

        foreach (var oldKey in oldKeys)
        {
            await _storage.DeleteAsync(oldKey, cancellationToken).ConfigureAwait(false);
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> DeleteAsync(Actor actor, Guid businessId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithImagesAsync(businessId, cancellationToken).ConfigureAwait(false);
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

        business.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _storage.DeleteAsync(image.StorageKey, cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> UpdateAsync(Actor actor, Guid businessId, Guid imageId, string? caption, int sortOrder, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindWithImagesAsync(businessId, cancellationToken).ConfigureAwait(false);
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
            return Result.Invalid(ErrorMessages.LaLeyendaNoPuedeSuperar150Caracteres, "Caption");
        }

        image.Caption = trimmed;
        image.SortOrder = Math.Clamp(sortOrder, 0, 1000);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
