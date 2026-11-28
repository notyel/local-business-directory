using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Moderation;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Common;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LocalBusinessDirectory.Infrastructure.Repositories;

public sealed class ReviewRepository(AppDbContext db) : EfRepository<Review>(db), IReviewRepository
{
    public Task<Review?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Review?> FindByUserAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default) =>
        Db.Reviews.FirstOrDefaultAsync(r => r.BusinessId == businessId && r.UserId == userId, cancellationToken);

    public Task<PagedResult<ReviewDto>> ListPublishedAsync(Guid businessId, ReviewSort sort, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Db.Reviews.AsNoTracking().Where(r => r.BusinessId == businessId && r.Status == ReviewStatus.Published);
        query = sort switch
        {
            ReviewSort.Highest => query.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt),
            ReviewSort.Lowest => query.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAt),
            _ => query.OrderByDescending(r => r.CreatedAt)
        };
        return query.Select(r => new ReviewDto(r.Id, r.UserId, r.User.DisplayName, r.Rating, r.Comment, r.CreatedAt, r.EditedAt, r.Status))
            .ToPagedAsync(page, pageSize, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetDistributionAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var rows = await Db.Reviews.AsNoTracking().Where(r => r.BusinessId == businessId && r.Status == ReviewStatus.Published)
            .GroupBy(r => r.Rating).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(cancellationToken);
        return Enumerable.Range(1, 5).ToDictionary(i => i, i => rows.FirstOrDefault(r => r.Key == i)?.Count ?? 0);
    }

    public async Task<IReadOnlyList<MyReviewDto>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await Db.Reviews.AsNoTracking().Where(r => r.UserId == userId).OrderByDescending(r => r.CreatedAt)
            .Select(r => new MyReviewDto(r.Id, r.BusinessId, r.Business.Name, r.Business.Slug, r.Rating, r.Comment, r.CreatedAt, r.EditedAt, r.Status))
            .ToListAsync(cancellationToken);

    public Task<int> CountCreatedByUserSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken = default) =>
        Db.Reviews.CountAsync(r => r.UserId == userId && r.CreatedAt >= sinceUtc, cancellationToken);

    public Task<PagedResult<AdminReviewRow>> SearchAsync(ReviewStatus? status, string? query, int page, int pageSize, CancellationToken cancellationToken = default)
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

        return reviews.OrderByDescending(r => r.CreatedAt)
            .Select(r => new AdminReviewRow(r.Id, r.Business.Name, r.Business.Slug, r.User.Email, r.Rating, r.Comment, r.Status, r.CreatedAt,
                Db.Reports.Count(x => x.ReviewId == r.Id && x.Status == ReportStatus.Open)))
            .ToPagedAsync(page, pageSize, cancellationToken);
    }
}

public sealed class FavoriteRepository(AppDbContext db) : IFavoriteRepository
{
    public Task<Favorite?> FindAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default) =>
        db.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.BusinessId == businessId, cancellationToken);

    public void Add(Favorite favorite) => db.Favorites.Add(favorite);

    public void Remove(Favorite favorite) => db.Favorites.Remove(favorite);

    public Task<PagedResult<Guid>> ListBusinessIdsAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default) =>
        db.Favorites.AsNoTracking()
            .Where(f => f.UserId == userId && f.Business.Status == BusinessStatus.Published)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => f.BusinessId)
            .ToPagedAsync(page, pageSize, cancellationToken);
}

public sealed class ReportRepository(AppDbContext db) : EfRepository<Report>(db), IReportRepository
{
    public Task<Report?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Reports.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> HasOpenReportAsync(Guid reporterId, Guid? businessId, Guid? reviewId, CancellationToken cancellationToken = default) =>
        reviewId is not null
            ? Db.Reports.AnyAsync(r => r.ReporterId == reporterId && r.ReviewId == reviewId && r.Status == ReportStatus.Open, cancellationToken)
            : Db.Reports.AnyAsync(r => r.ReporterId == reporterId && r.TargetType == ReportTargetType.Business && r.BusinessId == businessId && r.Status == ReportStatus.Open, cancellationToken);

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

    public async Task<IReadOnlyList<Report>> ListOpenForTargetAsync(Guid? businessId, Guid? reviewId, CancellationToken cancellationToken = default) =>
        reviewId is not null
            ? await Db.Reports.Where(r => r.ReviewId == reviewId && r.Status == ReportStatus.Open).ToListAsync(cancellationToken)
            : await Db.Reports.Where(r => r.BusinessId == businessId && r.TargetType == ReportTargetType.Business && r.Status == ReportStatus.Open).ToListAsync(cancellationToken);
}

public sealed class AdminBusinessRepository(AppDbContext db) : IAdminBusinessRepository
{
    public Task<PagedResult<AdminBusinessRow>> SearchAsync(BusinessStatus? status, string? query, bool? verified, int page, int pageSize, CancellationToken cancellationToken = default, ListingKind? kind = null)
    {
        var businesses = db.Businesses.AsNoTracking();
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
                db.Reports.Count(r => r.BusinessId == b.Id && r.TargetType == ReportTargetType.Business && r.Status == ReportStatus.Open), b.Kind))
            .ToPagedAsync(page, pageSize, cancellationToken);
    }
}

public sealed class OwnershipClaimRepository(AppDbContext db) : EfRepository<OwnershipClaim>(db), IOwnershipClaimRepository
{
    public Task<OwnershipClaim?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.OwnershipClaims.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> HasPendingAsync(Guid businessId, Guid claimantId, CancellationToken cancellationToken = default) =>
        Db.OwnershipClaims.AnyAsync(c => c.BusinessId == businessId && c.ClaimantId == claimantId && c.Status == ClaimStatus.Pending, cancellationToken);

    public async Task<IReadOnlyList<OwnershipClaim>> ListPendingForBusinessAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        await Db.OwnershipClaims.Where(c => c.BusinessId == businessId && c.Status == ClaimStatus.Pending).ToListAsync(cancellationToken);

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
