using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;

namespace LocalBusinessDirectory.Application.Engagement;

public sealed record FavoriteToggleResult(bool IsFavorite, int FavoriteCount);

public interface IFavoriteRepository
{
    Task<Favorite?> FindAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);
    void Add(Favorite favorite);
    void Remove(Favorite favorite);
    Task<PagedResult<Guid>> ListBusinessIdsAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
}

public interface IFavoriteService
{
    Task<Result<FavoriteToggleResult>> SetAsync(Guid userId, Guid businessId, bool favorite, CancellationToken cancellationToken = default);
    Task<bool> IsFavoriteAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);
    Task<PagedResult<BusinessCardDto>> ListAsync(Guid userId, int page, CancellationToken cancellationToken = default);
}

public sealed class FavoriteService(
    IFavoriteRepository favorites,
    IBusinessRepository businesses,
    IDirectoryService directory,
    IUnitOfWork unitOfWork,
    IClock clock) : IFavoriteService
{
    public async Task<Result<FavoriteToggleResult>> SetAsync(Guid userId, Guid businessId, bool favorite, CancellationToken cancellationToken = default)
    {
        var business = await businesses.FindAsync(businessId, cancellationToken);
        if (business is null || business.Status != BusinessStatus.Published)
        {
            return Result<FavoriteToggleResult>.NotFound();
        }

        var existing = await favorites.FindAsync(userId, businessId, cancellationToken);
        if (favorite && existing is null)
        {
            favorites.Add(new Favorite { UserId = userId, BusinessId = businessId, CreatedAt = clock.UtcNow });
        }
        else if (!favorite && existing is not null)
        {
            favorites.Remove(existing);
        }
        else
        {
            return Result.Success(new FavoriteToggleResult(favorite, business.FavoriteCount));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var count = await businesses.RecalculateFavoritesAsync(businessId, cancellationToken);
        return Result.Success(new FavoriteToggleResult(favorite, count));
    }

    public async Task<bool> IsFavoriteAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default) =>
        await favorites.FindAsync(userId, businessId, cancellationToken) is not null;

    public async Task<PagedResult<BusinessCardDto>> ListAsync(Guid userId, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 20);
        var ids = await favorites.ListBusinessIdsAsync(userId, p, size, cancellationToken);
        var cards = await directory.GetCardsAsync(ids.Items, cancellationToken);
        return new PagedResult<BusinessCardDto>(cards, ids.Page, ids.PageSize, ids.TotalCount);
    }
}
