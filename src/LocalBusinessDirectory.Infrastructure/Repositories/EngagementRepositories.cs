using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Moderation;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LocalBusinessDirectory.Infrastructure.Repositories;

/// <summary>Implementación de <see cref="IReviewRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
/// <param name="storage">Dependencia <see cref="IFileStorage"/>.</param>
public sealed class ReviewRepository(AppDbContext db, IFileStorage storage) : EfRepository<Review>(db), IReviewRepository
{
    private readonly IFileStorage _storage = storage ?? throw new ArgumentNullException(nameof(storage));

    /// <inheritdoc />
    public Task<Review?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Review?> FindByUserAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default) =>
        Db.Reviews.FirstOrDefaultAsync(r => r.BusinessId == businessId && r.UserId == userId, cancellationToken);

    /// <inheritdoc />
    public Task<Review?> FindByUserWithPhotosAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default) =>
        Db.Reviews.Include(r => r.Photos).FirstOrDefaultAsync(r => r.BusinessId == businessId && r.UserId == userId, cancellationToken);

    /// <inheritdoc />
    public Task<Review?> FindWithPhotosAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Reviews.Include(r => r.Photos).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<PagedResult<ReviewDto>> ListPublishedAsync(Guid businessId, ReviewSort sort, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Published(businessId);
        query = sort switch
        {
            ReviewSort.Highest => query.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt),
            ReviewSort.Lowest => query.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAt),
            ReviewSort.WithPhotos => query.Where(r => r.Photos.Any()).OrderByDescending(r => r.CreatedAt),
            _ => query.OrderByDescending(r => r.CreatedAt)
        };
        var paged = await query.Select(r => new ReviewDto(r.Id, r.UserId, r.User.DisplayName, r.Rating, r.Comment, r.CreatedAt, r.EditedAt, r.Status))
            .ToPagedAsync(page, pageSize, cancellationToken).ConfigureAwait(false);
        var photos = await PhotosByReviewAsync(paged.Items.Select(r => r.Id).ToList(), cancellationToken).ConfigureAwait(false);
        return new PagedResult<ReviewDto>(paged.Items.Select(r => r with { Photos = photos.GetValueOrDefault(r.Id, []) }).ToList(),
            paged.Page, paged.PageSize, paged.TotalCount);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyDictionary<int, int> Distribution, int WithPhotos)> GetDistributionAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var rows = await Published(businessId)
            .GroupBy(r => r.Rating)
            .Select(g => new { g.Key, Count = g.Count(), WithPhotos = g.Count(r => r.Photos.Any()) })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return (Enumerable.Range(1, 5).ToDictionary(i => i, i => rows.FirstOrDefault(r => r.Key == i)?.Count ?? 0), rows.Sum(r => r.WithPhotos));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReviewDto>> WithPhotosAsync(IReadOnlyList<ReviewDto> reviews, CancellationToken cancellationToken = default)
    {
        var photos = await PhotosByReviewAsync(reviews.Select(r => r.Id).ToList(), cancellationToken).ConfigureAwait(false);
        return reviews.Select(r => r with { Photos = photos.GetValueOrDefault(r.Id, []) }).ToList();
    }

    /// <inheritdoc />
    public async Task<ReviewDto?> FindMostHelpfulAsync(Guid businessId, int minRating, int maxRating, Guid? excludeId, CancellationToken cancellationToken = default)
    {
        // "Útil" = aporta evidencia (fotos) y detalle (comentario largo); a igualdad, la más reciente.
        var review = await Published(businessId)
            .Where(r => r.Rating >= minRating && r.Rating <= maxRating && (excludeId == null || r.Id != excludeId))
            .OrderByDescending(r => r.Photos.Any())
            .ThenByDescending(r => r.Comment.Length >= 120)
            .ThenByDescending(r => maxRating <= 3 ? -r.Rating : r.Rating)
            .ThenByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto(r.Id, r.UserId, r.User.DisplayName, r.Rating, r.Comment, r.CreatedAt, r.EditedAt, r.Status))
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        return review;
    }

    /// <inheritdoc />
    public async Task<PagedResult<CustomerPhotoDto>> ListCustomerPhotosAsync(Guid businessId, int take, CancellationToken cancellationToken = default)
    {
        var query = Db.ReviewPhotos.AsNoTracking()
            .Where(p => p.BusinessId == businessId && p.Review.Status == ReviewStatus.Published);
        var total = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var rows = await query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.SortOrder).Take(take)
            .Select(p => new { p.Id, p.ReviewId, p.StorageKey, p.Review.User.DisplayName, p.Review.Rating, p.CreatedAt })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var items = rows.Select(r => new CustomerPhotoDto(r.Id, r.ReviewId, _storage.GetPublicUrl(r.StorageKey), r.DisplayName, r.Rating, r.CreatedAt)).ToList();
        return new PagedResult<CustomerPhotoDto>(items, 1, take, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MyReviewDto>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var list = await Db.Reviews.AsNoTracking().Where(r => r.UserId == userId).OrderByDescending(r => r.CreatedAt)
            .Select(r => new MyReviewDto(r.Id, r.BusinessId, r.Business.Name, r.Business.Slug, r.Rating, r.Comment, r.CreatedAt, r.EditedAt, r.Status))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var photos = await PhotosByReviewAsync(list.Select(r => r.Id).ToList(), cancellationToken).ConfigureAwait(false);
        return list.Select(r => r with { Photos = photos.GetValueOrDefault(r.Id, []) }).ToList();
    }

    /// <inheritdoc />
    public Task<int> CountCreatedByUserSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
        Db.Reviews.CountAsync(r => r.UserId == userId && r.CreatedAt >= sinceUtc, cancellationToken);

    /// <inheritdoc />
    public async Task<PagedResult<AdminReviewRow>> SearchAsync(ReviewStatus? status, string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var reviews = Db.Reviews.AsNoTracking();
        if (status is not null)
        {
            reviews = reviews.Where(r => r.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = QueryableExtensions.LikePattern(query);
            reviews = reviews.Where(r => EF.Functions.ILike(r.Comment, pattern) || EF.Functions.ILike(r.Business.Name, pattern) || EF.Functions.ILike(r.User.Email, pattern));
        }

        var paged = await reviews.OrderByDescending(r => r.CreatedAt)
            .Select(r => new AdminReviewRow(r.Id, r.Business.Name, r.Business.Slug, r.User.Email, r.Rating, r.Comment, r.Status, r.CreatedAt,
                Db.Reports.Count(x => x.ReviewId == r.Id && x.Status == ReportStatus.Open)))
            .ToPagedAsync(page, pageSize, cancellationToken).ConfigureAwait(false);
        var photos = await PhotosByReviewAsync(paged.Items.Select(r => r.Id).ToList(), cancellationToken).ConfigureAwait(false);
        return new PagedResult<AdminReviewRow>(paged.Items.Select(r => r with { Photos = photos.GetValueOrDefault(r.Id, []) }).ToList(),
            paged.Page, paged.PageSize, paged.TotalCount);
    }

    private IQueryable<Review> Published(Guid businessId) =>
        Db.Reviews.AsNoTracking().Where(r => r.BusinessId == businessId && r.Status == ReviewStatus.Published);

    /// <summary>Fotos de varias reseñas en una sola consulta (evita N+1).</summary>
    private async Task<Dictionary<Guid, IReadOnlyList<ReviewPhotoDto>>> PhotosByReviewAsync(IReadOnlyCollection<Guid> reviewIds, CancellationToken cancellationToken)
    {
        if (reviewIds.Count == 0)
        {
            return [];
        }

        var rows = await Db.ReviewPhotos.AsNoTracking().Where(p => reviewIds.Contains(p.ReviewId))
            .OrderBy(p => p.SortOrder).ThenBy(p => p.CreatedAt)
            .Select(p => new { p.Id, p.ReviewId, p.StorageKey })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return rows.GroupBy(r => r.ReviewId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ReviewPhotoDto>)g.Select(r => new ReviewPhotoDto(r.Id, _storage.GetPublicUrl(r.StorageKey))).ToList());
    }
}

/// <summary>Implementación de <see cref="IFavoriteRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class FavoriteRepository(AppDbContext db) : IFavoriteRepository
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <inheritdoc />
    public Task<Favorite?> FindAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default) =>
        _db.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.BusinessId == businessId, cancellationToken);

    /// <inheritdoc />
    public void Add(Favorite favorite) => _db.Favorites.Add(favorite);

    /// <inheritdoc />
    public void Remove(Favorite favorite) => _db.Favorites.Remove(favorite);

    /// <inheritdoc />
    public Task<PagedResult<Guid>> ListBusinessIdsAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default, ListingKind? kind = null) =>
        Published(userId)
            .Where(f => kind == null || f.Business.Kind == kind)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => f.BusinessId)
            .ToPagedAsync(page, pageSize, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<ListingKind, int>> CountByKindAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await Published(userId)
            .GroupBy(f => f.Business.Kind)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken).ConfigureAwait(false);

    private IQueryable<Favorite> Published(Guid userId) =>
        _db.Favorites.AsNoTracking().Where(f => f.UserId == userId && f.Business.Status == BusinessStatus.Published);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ListAllBusinessIdsAsync(Guid userId, int max, CancellationToken cancellationToken = default) =>
        await _db.Favorites.AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => f.BusinessId)
            .Take(max)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
}

/// <summary>Implementación de <see cref="IReportRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class ReportRepository(AppDbContext db) : EfRepository<Report>(db), IReportRepository
{
    /// <inheritdoc />
    public Task<Report?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Reports.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasOpenReportAsync(Guid reporterId, Guid? businessId, Guid? reviewId, CancellationToken cancellationToken = default) =>
        reviewId is not null
            ? Db.Reports.AnyAsync(r => r.ReporterId == reporterId && r.ReviewId == reviewId && r.Status == ReportStatus.Open, cancellationToken)
            : Db.Reports.AnyAsync(r => r.ReporterId == reporterId && r.TargetType == ReportTargetType.Business && r.BusinessId == businessId && r.Status == ReportStatus.Open, cancellationToken);

    /// <inheritdoc />
    public Task<PagedResult<ReportRow>> SearchAsync(ReportStatus? status, ReportTargetType? targetType, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var reports = Db.Reports.AsNoTracking().IgnoreQueryFilters();
        if (status is not null)
        {
            reports = reports.Where(r => r.Status == status);
        }

        if (targetType is not null)
        {
            reports = reports.Where(r => r.TargetType == targetType);
        }

        return reports.OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReportRow(
                r.Id, r.TargetType, r.Reason, r.Details, r.Status, r.CreatedAt, r.Reporter.Email,
                r.BusinessId, r.Business != null ? r.Business.Name : null, r.Business != null ? r.Business.Slug : null, r.Business != null ? r.Business.Status : null,
                r.ReviewId, r.Review != null ? r.Review.Comment : null, r.Review != null ? r.Review.Rating : null, r.Review != null ? r.Review.Status : null,
                r.ResolutionNote, r.ResolvedAt))
            .ToPagedAsync(page, pageSize, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Report>> ListOpenForTargetAsync(Guid? businessId, Guid? reviewId, CancellationToken cancellationToken = default) =>
        reviewId is not null
            ? await Db.Reports.Where(r => r.ReviewId == reviewId && r.Status == ReportStatus.Open).ToListAsync(cancellationToken).ConfigureAwait(false)
            : await Db.Reports.Where(r => r.BusinessId == businessId && r.TargetType == ReportTargetType.Business && r.Status == ReportStatus.Open).ToListAsync(cancellationToken).ConfigureAwait(false);
}

/// <summary>Implementación de <see cref="IAdminBusinessRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class AdminBusinessRepository(AppDbContext db) : IAdminBusinessRepository
{
    private readonly AppDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <inheritdoc />
    public Task<PagedResult<AdminBusinessRow>> SearchAsync(BusinessStatus? status, string? query, bool? verified, int page, int pageSize, CancellationToken cancellationToken = default, ListingKind? kind = null)
    {
        var businesses = _db.Businesses.AsNoTracking();
        if (kind is not null)
        {
            businesses = businesses.Where(b => b.Kind == kind);
        }

        if (status is not null)
        {
            businesses = businesses.Where(b => b.Status == status);
        }

        if (verified is not null)
        {
            businesses = businesses.Where(b => b.IsVerified == verified);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = QueryableExtensions.LikePattern(TextUtils.NormalizeForComparison(query));
            var raw = QueryableExtensions.LikePattern(query);
            businesses = businesses.Where(b => EF.Functions.ILike(b.NormalizedName, pattern) || EF.Functions.ILike(b.Slug, raw) ||
                                               (b.Owner != null && EF.Functions.ILike(b.Owner.Email, raw)));
        }

        return businesses.OrderByDescending(b => b.CreatedAt)
            .Select(b => new AdminBusinessRow(b.Id, b.Name, b.Slug, b.Status, b.StatusReason, b.IsVerified, b.Municipality.Name,
                b.Owner != null ? b.Owner.Email : null, b.CreatedAt,
                _db.Reports.Count(r => r.BusinessId == b.Id && r.TargetType == ReportTargetType.Business && r.Status == ReportStatus.Open), b.Kind))
            .ToPagedAsync(page, pageSize, cancellationToken);
    }
}

/// <summary>Implementación de <see cref="IOwnershipClaimRepository"/>.</summary>
/// <param name="db">Contexto de base de datos.</param>
public sealed class OwnershipClaimRepository(AppDbContext db) : EfRepository<OwnershipClaim>(db), IOwnershipClaimRepository
{
    /// <inheritdoc />
    public Task<OwnershipClaim?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.OwnershipClaims.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasPendingAsync(Guid businessId, Guid claimantId, CancellationToken cancellationToken = default) =>
        Db.OwnershipClaims.AnyAsync(c => c.BusinessId == businessId && c.ClaimantId == claimantId && c.Status == ClaimStatus.Pending, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OwnershipClaim>> ListPendingForBusinessAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        await Db.OwnershipClaims.Where(c => c.BusinessId == businessId && c.Status == ClaimStatus.Pending).ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task<PagedResult<ClaimRow>> SearchAsync(ClaimStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var claims = Db.OwnershipClaims.AsNoTracking();
        if (status is not null)
        {
            claims = claims.Where(c => c.Status == status);
        }

        return claims.OrderByDescending(c => c.CreatedAt)
            .Select(c => new ClaimRow(c.Id, c.BusinessId, c.Business.Name, c.Business.Slug, c.Business.Owner != null ? c.Business.Owner.Email : null,
                c.Claimant.Email, c.Claimant.DisplayName, c.Position, c.ContactPhone, c.Evidence, c.Status, c.CreatedAt, c.ReviewNote))
            .ToPagedAsync(page, pageSize, cancellationToken);
    }
}
