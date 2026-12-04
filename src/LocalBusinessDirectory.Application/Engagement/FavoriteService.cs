using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;

namespace LocalBusinessDirectory.Application.Engagement;

public sealed record FavoriteToggleResult(bool IsFavorite, int FavoriteCount);

/// <summary>Página de favoritos del panel: la lista (filtrada por tipo si se pide) y los totales por tipo de todos los guardados.</summary>
public sealed record FavoriteListDto(PagedResult<BusinessCardDto> Items, ListingKind? Kind, int BusinessCount, int PlaceCount)
{
    public int TotalCount => BusinessCount + PlaceCount;
}

public interface IFavoriteRepository
{
    Task<Favorite?> FindAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);
    void Add(Favorite favorite);
    void Remove(Favorite favorite);
    Task<PagedResult<Guid>> ListBusinessIdsAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default, ListingKind? kind = null);

    /// <summary>Cuántas fichas publicadas de cada tipo tiene guardadas el usuario.</summary>
    Task<IReadOnlyDictionary<ListingKind, int>> CountByKindAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> ListAllBusinessIdsAsync(Guid userId, int max, CancellationToken cancellationToken = default);
}

public interface IFavoriteService
{
    Task<Result<FavoriteToggleResult>> SetAsync(Guid userId, Guid businessId, bool favorite, CancellationToken cancellationToken = default);
    Task<bool> IsFavoriteAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Fichas guardadas por el usuario (estado del corazón en las tarjetas), hasta las 1000 más recientes.</summary>
    Task<IReadOnlySet<Guid>> GetFavoriteIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<FavoriteListDto> ListAsync(Guid userId, int page, ListingKind? kind = null, CancellationToken cancellationToken = default);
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

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is UniqueConstraintException or ConcurrencyConflictException)
        {
            // Doble clic o dos pestañas: otra petición ya guardó (o ya quitó) el mismo favorito.
            // El resultado deseado ya es el estado actual, así que la operación es idempotente.
        }

        var count = await businesses.RecalculateFavoritesAsync(businessId, cancellationToken);
        return Result.Success(new FavoriteToggleResult(favorite, count));
    }

    public async Task<bool> IsFavoriteAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default) =>
        await favorites.FindAsync(userId, businessId, cancellationToken) is not null;

    public async Task<IReadOnlySet<Guid>> GetFavoriteIdsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        (await favorites.ListAllBusinessIdsAsync(userId, 1000, cancellationToken)).ToHashSet();

    public async Task<FavoriteListDto> ListAsync(Guid userId, int page, ListingKind? kind = null, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 20);
        var ids = await favorites.ListBusinessIdsAsync(userId, p, size, cancellationToken, kind);
        var cards = await directory.GetCardsAsync(ids.Items, cancellationToken);
        var counts = await favorites.CountByKindAsync(userId, cancellationToken);
        return new FavoriteListDto(new PagedResult<BusinessCardDto>(cards, ids.Page, ids.PageSize, ids.TotalCount), kind,
            counts.GetValueOrDefault(ListingKind.Business), counts.GetValueOrDefault(ListingKind.Place));
    }
}
