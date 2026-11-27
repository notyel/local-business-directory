using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Engagement;

public enum ReviewSort
{
    Newest = 0,
    Highest = 1,
    Lowest = 2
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

public sealed record ReviewDto(Guid Id, Guid UserId, string AuthorName, int Rating, string Comment, DateTime CreatedAt, DateTime? EditedAt, ReviewStatus Status);

public sealed record MyReviewDto(Guid Id, Guid BusinessId, string BusinessName, string BusinessSlug, int Rating, string Comment, DateTime CreatedAt, DateTime? EditedAt, ReviewStatus Status);

public sealed record ReviewSummaryDto(decimal Average, int Count, IReadOnlyDictionary<int, int> Distribution);

public sealed record ReviewPageDto(PagedResult<ReviewDto> Reviews, ReviewSummaryDto Summary, ReviewSort Sort);

public sealed record AdminReviewRow(Guid Id, string BusinessName, string BusinessSlug, string AuthorEmail, int Rating, string Comment, ReviewStatus Status, DateTime CreatedAt, int OpenReports);

public interface IReviewRepository : IRepository<Review>
{
    Task<Review?> FindAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Review?> FindByUserAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);
    Task<PagedResult<ReviewDto>> ListPublishedAsync(Guid businessId, ReviewSort sort, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<int, int>> GetDistributionAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MyReviewDto>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<int> CountCreatedByUserSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminReviewRow>> SearchAsync(ReviewStatus? status, string? query, int page, int pageSize, CancellationToken cancellationToken = default);
}

public interface IReviewService
{
    Task<ReviewPageDto> GetPageAsync(Guid businessId, ReviewSort sort, int page, CancellationToken cancellationToken = default);
    Task<ReviewDto?> GetViewerReviewAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);
    Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Actor actor, Guid reviewId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MyReviewDto>> ListMineAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class ReviewService(
    IReviewRepository reviews,
    IBusinessRepository businesses,
    IUserRepository users,
    IEmailQueue emailQueue,
    IAppUrls urls,
    IUnitOfWork unitOfWork,
    IClock clock) : IReviewService
{
    public const int MaxNewReviewsPerDay = 10;
    public const int PageSize = 10;

    public async Task<ReviewPageDto> GetPageAsync(Guid businessId, ReviewSort sort, int page, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(sort))
        {
            sort = ReviewSort.Newest;
        }

        var (p, size) = Paging.Normalize(page, PageSize, PageSize, PageSize);
        var list = await reviews.ListPublishedAsync(businessId, sort, p, size, cancellationToken);
        var distribution = await reviews.GetDistributionAsync(businessId, cancellationToken);
        var count = distribution.Values.Sum();
        var average = count == 0 ? 0 : Math.Round((decimal)distribution.Sum(d => d.Key * d.Value) / count, 2);
        return new ReviewPageDto(list, new ReviewSummaryDto(average, count, distribution), sort);
    }

    public async Task<ReviewDto?> GetViewerReviewAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default)
    {
        var review = await reviews.FindByUserAsync(businessId, userId, cancellationToken);
        return review is null ? null : new ReviewDto(review.Id, review.UserId, string.Empty, review.Rating, review.Comment, review.CreatedAt, review.EditedAt, review.Status);
    }

    public async Task<Result> SaveAsync(Actor actor, Guid businessId, ReviewInput input, CancellationToken cancellationToken = default)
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
        var existing = await reviews.FindByUserAsync(businessId, actor.UserId, cancellationToken);
        if (existing is null)
        {
            if (await reviews.CountCreatedByUserSinceAsync(actor.UserId, now.AddDays(-1), cancellationToken) >= MaxNewReviewsPerDay)
            {
                return Result.Invalid($"Alcanzaste el límite de {MaxNewReviewsPerDay} reseñas nuevas en 24 horas.");
            }

            reviews.Add(new Review { BusinessId = businessId, UserId = actor.UserId, Rating = input.Rating!.Value, Comment = comment });
            if (business.OwnerId is { } ownerId)
            {
                var owner = await users.FindByIdAsync(ownerId, cancellationToken);
                if (owner is { Status: UserStatus.Active })
                {
                    emailQueue.Enqueue(owner.Email, EmailTemplates.NewReview(owner.DisplayName, business.Name, input.Rating.Value, urls.BusinessPage(business.Slug) + "#resenas"));
                }
            }
        }
        else
        {
            if (existing.Status == ReviewStatus.Hidden)
            {
                return Result.Invalid("Tu reseña fue ocultada por moderación y no puede editarse.");
            }

            existing.Rating = input.Rating!.Value;
            existing.Comment = comment;
            existing.EditedAt = now;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await businesses.RecalculateRatingAsync(businessId, cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Actor actor, Guid reviewId, CancellationToken cancellationToken = default)
    {
        var review = await reviews.FindAsync(reviewId, cancellationToken);
        if (review is null || (review.UserId != actor.UserId && !actor.IsAdmin))
        {
            return Result.NotFound();
        }

        reviews.Remove(review);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await businesses.RecalculateRatingAsync(review.BusinessId, cancellationToken);
        return Result.Success();
    }

    public Task<IReadOnlyList<MyReviewDto>> ListMineAsync(Guid userId, CancellationToken cancellationToken = default) =>
        reviews.ListByUserAsync(userId, cancellationToken);
}
