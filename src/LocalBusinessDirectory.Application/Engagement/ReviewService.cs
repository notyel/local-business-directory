using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Engagement;

public enum ReviewSort
{
    Newest = 0,
    Highest = 1,
    Lowest = 2,

    /// <summary>Solo reseñas con fotos, de la más reciente a la más antigua.</summary>
    WithPhotos = 3
}

public sealed class ReviewInput
{
    [Required(ErrorMessage = "Selecciona una calificación.")]
    [Range(Review.MinRating, Review.MaxRating, ErrorMessage = "La calificación debe estar entre 1 y 5 estrellas.")]
    [Display(Name = "Calificación")]
    public int? Rating { get; set; }

    [Required(ErrorMessage = "Escribe tu comentario.")]
    [StringLength(Review.MaxCommentLength, MinimumLength = Review.MinCommentLength, ErrorMessage = "El comentario debe tener entre 20 y 2.000 caracteres.")]
    [Display(Name = "Comentario")]
    public string Comment { get; set; } = string.Empty;
}

public sealed record ReviewPhotoDto(Guid Id, string Url);

public sealed record ReviewDto(Guid Id, Guid UserId, string AuthorName, int Rating, string Comment, DateTime CreatedAt, DateTime? EditedAt, ReviewStatus Status)
{
    public IReadOnlyList<ReviewPhotoDto> Photos { get; init; } = [];
}

public sealed record MyReviewDto(Guid Id, Guid BusinessId, string BusinessName, string BusinessSlug, int Rating, string Comment, DateTime CreatedAt, DateTime? EditedAt, ReviewStatus Status)
{
    public IReadOnlyList<ReviewPhotoDto> Photos { get; init; } = [];
}

public sealed record ReviewSummaryDto(decimal Average, int Count, IReadOnlyDictionary<int, int> Distribution)
{
    /// <summary>Reseñas publicadas que tienen al menos una foto.</summary>
    public int WithPhotosCount { get; init; }

    /// <summary>Porcentaje de reseñas de 4 o 5 estrellas.</summary>
    public int RecommendPercent => Count == 0
        ? 0
        : (int)Math.Round(100m * (Distribution.GetValueOrDefault(4) + Distribution.GetValueOrDefault(5)) / Count);
}

/// <summary>Foto de un cliente en la galería destacada de la ficha.</summary>
public sealed record CustomerPhotoDto(Guid Id, Guid ReviewId, string Url, string AuthorName, int Rating, DateTime CreatedAt);

public enum ReviewHighlightKind
{
    Positive = 1,
    Critical = 2
}

/// <summary>Opinión destacada, al estilo de los marketplaces: la positiva y la crítica más útiles, con fotos primero.</summary>
public sealed record HighlightedReviewDto(ReviewDto Review, ReviewHighlightKind Kind);

public sealed record ReviewPageDto(PagedResult<ReviewDto> Reviews, ReviewSummaryDto Summary, ReviewSort Sort)
{
    public IReadOnlyList<HighlightedReviewDto> Highlights { get; init; } = [];
    public IReadOnlyList<CustomerPhotoDto> CustomerPhotos { get; init; } = [];
    public int TotalCustomerPhotos { get; init; }
}

/// <summary>Fotos nuevas y fotos a quitar al guardar una reseña.</summary>
public sealed record ReviewPhotoChanges(IReadOnlyList<ImageUpload> Added, IReadOnlyCollection<Guid> RemovedIds)
{
    public static ReviewPhotoChanges None { get; } = new([], []);
}

public sealed record AdminReviewRow(Guid Id, string BusinessName, string BusinessSlug, string AuthorEmail, int Rating, string Comment, ReviewStatus Status, DateTime CreatedAt, int OpenReports)
{
    public IReadOnlyList<ReviewPhotoDto> Photos { get; init; } = [];
}

public interface IReviewRepository : IRepository<Review>
{
    Task<Review?> FindAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Review?> FindByUserAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Igual que <see cref="FindByUserAsync"/> pero con las fotos cargadas (para editar).</summary>
    Task<Review?> FindByUserWithPhotosAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);
    Task<Review?> FindWithPhotosAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<ReviewDto>> ListPublishedAsync(Guid businessId, ReviewSort sort, int page, int pageSize, CancellationToken cancellationToken = default);
    /// <summary>Reseñas publicadas por estrella y cuántas tienen fotos, en una sola consulta.</summary>
    Task<(IReadOnlyDictionary<int, int> Distribution, int WithPhotos)> GetDistributionAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Reseña publicada más útil del rango de calificación: con fotos primero, luego la más detallada y reciente. Sin fotos cargadas.</summary>
    Task<ReviewDto?> FindMostHelpfulAsync(Guid businessId, int minRating, int maxRating, Guid? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Completa las fotos de varias reseñas con una sola consulta.</summary>
    Task<IReadOnlyList<ReviewDto>> WithPhotosAsync(IReadOnlyList<ReviewDto> reviews, CancellationToken cancellationToken = default);

    /// <summary>Fotos de reseñas publicadas, de la más reciente a la más antigua.</summary>
    Task<PagedResult<CustomerPhotoDto>> ListCustomerPhotosAsync(Guid businessId, int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MyReviewDto>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<int> CountCreatedByUserSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminReviewRow>> SearchAsync(ReviewStatus? status, string? query, int page, int pageSize, CancellationToken cancellationToken = default);
}

public interface IReviewService
{
    Task<ReviewPageDto> GetPageAsync(Guid businessId, ReviewSort sort, int page, CancellationToken cancellationToken = default);
    Task<ReviewDto?> GetViewerReviewAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);
    Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, CancellationToken cancellationToken = default);

    /// <summary>Crea o edita la reseña del usuario y, en la misma operación, agrega o quita fotos de su experiencia.</summary>
    Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, ReviewPhotoChanges photos, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Actor actor, Guid reviewId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MyReviewDto>> ListMineAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class ReviewService(
    IReviewRepository reviews,
    IBusinessRepository businesses,
    IUserRepository users,
    IEmailQueue emailQueue,
    IAppUrls urls,
    IFileStorage storage,
    IPlanLimitService planLimits,
    IUnitOfWork unitOfWork,
    IClock clock) : IReviewService
{
    public const int MaxNewReviewsPerDay = 10;
    public const int PageSize = 10;
    public const int CustomerPhotosShown = 12;

    /// <summary>Con menos reseñas no tiene sentido destacar: se ven todas de un vistazo.</summary>
    public const int MinReviewsForHighlights = 3;

    public async Task<ReviewPageDto> GetPageAsync(Guid businessId, ReviewSort sort, int page, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(sort))
        {
            sort = ReviewSort.Newest;
        }

        // Sin plan activo las fotos de reseñas no se muestran (se conservan y reaparecen al activar un plan).
        var business = await businesses.FindAsync(businessId, cancellationToken);
        var photosEnabled = business is not null && await PhotosEnabledAsync(business, cancellationToken);
        if (!photosEnabled && sort == ReviewSort.WithPhotos)
        {
            sort = ReviewSort.Newest;
        }

        var (p, size) = Paging.Normalize(page, PageSize, PageSize, PageSize);
        var list = await reviews.ListPublishedAsync(businessId, sort, p, size, cancellationToken);
        var (distribution, withPhotos) = await reviews.GetDistributionAsync(businessId, cancellationToken);
        if (!photosEnabled)
        {
            withPhotos = 0;
            list = new PagedResult<ReviewDto>(list.Items.Select(r => r with { Photos = [] }).ToList(), list.Page, list.PageSize, list.TotalCount);
        }

        var count = distribution.Values.Sum();
        var average = count == 0 ? 0 : Math.Round((decimal)distribution.Sum(d => d.Key * d.Value) / count, 2);
        var summary = new ReviewSummaryDto(average, count, distribution) { WithPhotosCount = withPhotos };

        var highlights = new List<HighlightedReviewDto>();
        if (count >= MinReviewsForHighlights && p == 1)
        {
            var positive = await reviews.FindMostHelpfulAsync(businessId, 4, 5, null, cancellationToken);
            var critical = await reviews.FindMostHelpfulAsync(businessId, 1, 3, positive?.Id, cancellationToken);
            var picked = new[] { positive, critical }.Where(r => r is not null).Cast<ReviewDto>().ToList();
            var withPhotoList = photosEnabled ? await reviews.WithPhotosAsync(picked, cancellationToken) : picked;
            highlights.AddRange(withPhotoList.Select(r => new HighlightedReviewDto(r, r.Id == positive?.Id ? ReviewHighlightKind.Positive : ReviewHighlightKind.Critical)));
        }

        var photos = summary.WithPhotosCount == 0
            ? new PagedResult<CustomerPhotoDto>([], 1, CustomerPhotosShown, 0)
            : await reviews.ListCustomerPhotosAsync(businessId, CustomerPhotosShown, cancellationToken);

        return new ReviewPageDto(list, summary, sort)
        {
            Highlights = highlights,
            CustomerPhotos = photos.Items,
            TotalCustomerPhotos = photos.TotalCount
        };
    }

    /// <summary>
    /// Las reseñas con fotos son un beneficio de los planes de pago. Los lugares de interés (editoriales, sin plan) siempre las admiten.
    /// </summary>
    private async Task<bool> PhotosEnabledAsync(Business business, CancellationToken cancellationToken) =>
        business.IsPlace || (await planLimits.GetForBusinessAsync(business.Id, cancellationToken)).AllowsReviewPhotos;

    public async Task<ReviewDto?> GetViewerReviewAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default)
    {
        var review = await reviews.FindByUserWithPhotosAsync(businessId, userId, cancellationToken);
        return review is null
            ? null
            : new ReviewDto(review.Id, review.UserId, string.Empty, review.Rating, review.Comment, review.CreatedAt, review.EditedAt, review.Status)
            {
                Photos = review.Photos.OrderBy(ph => ph.SortOrder).ThenBy(ph => ph.CreatedAt)
                    .Select(ph => new ReviewPhotoDto(ph.Id, storage.GetPublicUrl(ph.StorageKey))).ToList()
            };
    }

    public Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, CancellationToken cancellationToken = default) =>
        SaveAsync(actor, businessId, input, ReviewPhotoChanges.None, cancellationToken);

    public async Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, ReviewPhotoChanges photos, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(actor.UserId, cancellationToken);
        if (user is null || user.Status != UserStatus.Active)
        {
            return Result.Forbidden();
        }

        if (!user.IsEmailVerified)
        {
            return Result.Forbidden("Debes verificar tu correo antes de escribir reseñas.");
        }

        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || business.Status != BusinessStatus.Published)
        {
            return Result.NotFound();
        }

        if (business.IsOwnedBy(actor.UserId))
        {
            return Result.Invalid("No puedes reseñar tu propio negocio.");
        }

        var errors = new ValidationErrors();
        var comment = input.Comment?.Trim() ?? string.Empty;
        errors.AddIf(input.Rating is not (>= Review.MinRating and <= Review.MaxRating), nameof(ReviewInput.Rating), "La calificación debe estar entre 1 y 5 estrellas.");
        errors.AddIf(comment.Length is < Review.MinCommentLength or > Review.MaxCommentLength, nameof(ReviewInput.Comment), "El comentario debe tener entre 20 y 2.000 caracteres.");
        if (errors.HasErrors)
        {
            return errors.ToResult();
        }

        var now = clock.UtcNow;
        var existing = await reviews.FindByUserWithPhotosAsync(businessId, actor.UserId, cancellationToken);
        if (existing?.Status == ReviewStatus.Hidden)
        {
            return Result.Invalid("Tu reseña fue ocultada por moderación y no puede editarse.");
        }

        if (photos.Added.Count > 0 && !await PhotosEnabledAsync(business, cancellationToken))
        {
            return Result.Invalid("Este negocio aún no tiene activas las reseñas con fotos. Puedes publicar tu reseña sin fotos.", "Photos");
        }

        var kept = existing?.Photos.Count(ph => !photos.RemovedIds.Contains(ph.Id)) ?? 0;
        if (kept + photos.Added.Count > ReviewPhoto.MaxPerReview)
        {
            return Result.Invalid($"Puedes adjuntar hasta {ReviewPhoto.MaxPerReview} fotos por reseña.", "Photos");
        }

        if (existing is null && await reviews.CountCreatedByUserSinceAsync(actor.UserId, now.AddDays(-1), cancellationToken) >= MaxNewReviewsPerDay)
        {
            return Result.Invalid($"Alcanzaste el límite de {MaxNewReviewsPerDay} reseñas nuevas en 24 horas.");
        }

        // Las fotos se validan por completo (tamaño y firma real) antes de escribir nada en el almacenamiento.
        var prepared = new List<PreparedImage>();
        try
        {
            foreach (var upload in photos.Added)
            {
                var (image, error) = await PreparedImage.ReadAsync(upload, cancellationToken);
                if (error is not null)
                {
                    return Result.Invalid(error, "Photos");
                }

                prepared.Add(image!);
            }

            var review = existing ?? new Review { BusinessId = businessId, UserId = actor.UserId };
            review.Rating = input.Rating!.Value;
            review.Comment = comment;
            if (existing is null)
            {
                reviews.Add(review);
            }
            else
            {
                review.EditedAt = now;
            }

            var removedKeys = new List<string>();
            foreach (var photo in review.Photos.Where(ph => photos.RemovedIds.Contains(ph.Id)).ToList())
            {
                removedKeys.Add(photo.StorageKey);
                review.Photos.Remove(photo);
            }

            var savedKeys = new List<string>();
            var order = review.Photos.Count == 0 ? 0 : review.Photos.Max(ph => ph.SortOrder) + 1;
            foreach (var image in prepared)
            {
                image.Buffer.Position = 0;
                var key = await storage.SaveAsync(image.Buffer, $"reviews/{businessId:N}", image.Extension, cancellationToken);
                savedKeys.Add(key);
                review.Photos.Add(new ReviewPhoto
                {
                    ReviewId = review.Id,
                    BusinessId = businessId,
                    StorageKey = key,
                    ContentType = image.ContentType,
                    SizeBytes = image.Buffer.Length,
                    SortOrder = order++,
                    CreatedAt = now
                });
            }

            if (existing is null && business.OwnerId is { } ownerId)
            {
                var owner = await users.FindByIdAsync(ownerId, cancellationToken);
                if (owner is { Status: UserStatus.Active })
                {
                    emailQueue.Enqueue(owner.Email, EmailTemplates.NewReview(owner.DisplayName, business.Name, review.Rating,
                        urls.BusinessPage(business.Slug) + "#resenas", savedKeys.Count));
                }
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueConstraintException)
            {
                // Dos envíos simultáneos de la primera reseña (doble clic, dos pestañas): gana el primero.
                await DeleteFilesAsync(savedKeys);
                return Result.Invalid("Ya publicaste una reseña para este lugar. Recarga la página para editarla.");
            }
            catch
            {
                await DeleteFilesAsync(savedKeys);
                throw;
            }

            await DeleteFilesAsync(removedKeys);
        }
        finally
        {
            foreach (var image in prepared)
            {
                await image.Buffer.DisposeAsync();
            }
        }

        await businesses.RecalculateRatingAsync(businessId, cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Actor actor, Guid reviewId, CancellationToken cancellationToken = default)
    {
        var review = await reviews.FindWithPhotosAsync(reviewId, cancellationToken);
        if (review is null || (review.UserId != actor.UserId && !actor.IsAdmin))
        {
            return Result.NotFound();
        }

        var keys = review.Photos.Select(ph => ph.StorageKey).ToList();
        reviews.Remove(review);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await DeleteFilesAsync(keys);
        await businesses.RecalculateRatingAsync(review.BusinessId, cancellationToken);
        return Result.Success();
    }

    public Task<IReadOnlyList<MyReviewDto>> ListMineAsync(Guid userId, CancellationToken cancellationToken = default) =>
        reviews.ListByUserAsync(userId, cancellationToken);

    private async Task DeleteFilesAsync(IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
    }

    /// <summary>Imagen leída en memoria y validada por tamaño y firma (JPEG, PNG o WebP).</summary>
    private sealed record PreparedImage(MemoryStream Buffer, string ContentType, string Extension)
    {
        public static async Task<(PreparedImage? Image, string? Error)> ReadAsync(ImageUpload upload, CancellationToken cancellationToken)
        {
            if (upload.Length <= 0)
            {
                return (null, "Una de las fotos está vacía.");
            }

            if (upload.Length > ImageSignature.MaxBytes)
            {
                return (null, "Cada foto puede pesar hasta 5 MB.");
            }

            var buffer = new MemoryStream();
            await upload.Content.CopyToAsync(buffer, cancellationToken);
            if (buffer.Length > ImageSignature.MaxBytes)
            {
                await buffer.DisposeAsync();
                return (null, "Cada foto puede pesar hasta 5 MB.");
            }

            var type = ImageSignature.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
            if (type is null)
            {
                await buffer.DisposeAsync();
                return (null, "Formato de foto no permitido. Usa imágenes JPEG, PNG o WebP.");
            }

            return (new PreparedImage(buffer, type.Value.ContentType, type.Value.Extension), null);
        }
    }
}
