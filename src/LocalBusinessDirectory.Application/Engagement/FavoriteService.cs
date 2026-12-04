using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;

namespace LocalBusinessDirectory.Application.Engagement;

/// <summary>Resultado de marcar o quitar un favorito.</summary>
/// <param name="IsFavorite">Si es favorito del usuario.</param>
/// <param name="FavoriteCount">Veces guardado como favorito.</param>
public sealed record FavoriteToggleResult(bool IsFavorite, int FavoriteCount);

/// <summary>Página de favoritos del panel: la lista (filtrada por tipo si se pide) y los totales por tipo de todos los guardados.</summary>
/// <param name="Items">Elementos.</param>
/// <param name="Kind">Tipo.</param>
/// <param name="BusinessCount">Total de negocios.</param>
/// <param name="PlaceCount">Total de lugares de interés.</param>
public sealed record FavoriteListDto(PagedResult<BusinessCardDto> Items, ListingKind? Kind, int BusinessCount, int PlaceCount)
{
    /// <summary>Total de elementos.</summary>
    public int TotalCount => BusinessCount + PlaceCount;
}

/// <summary>Persistencia de favoritos.</summary>
public interface IFavoriteRepository
{
    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Favorite?> FindAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Agrega un favorito.</summary>
    /// <param name="favorite">Favorito.</param>
    void Add(Favorite favorite);

    /// <summary>Quita un favorito.</summary>
    /// <param name="favorite">Favorito.</param>
    void Remove(Favorite favorite);

    /// <summary>Página de identificadores de favoritos.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <param name="kind">Tipo.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<Guid>> ListBusinessIdsAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default, ListingKind? kind = null);

    /// <summary>Cuántas fichas publicadas de cada tipo tiene guardadas el usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyDictionary<ListingKind, int>> CountByKindAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Identificadores de los favoritos más recientes.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="max">Máximo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<Guid>> ListAllBusinessIdsAsync(Guid userId, int max, CancellationToken cancellationToken = default);
}

/// <summary>Favoritos de los usuarios.</summary>
public interface IFavoriteService
{
    /// <summary>Marca o quita un favorito.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="favorite">Si se marca como favorito.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>FavoriteToggleResult</c>).</returns>
    Task<Result<FavoriteToggleResult>> SetAsync(Guid userId, Guid businessId, bool favorite, CancellationToken cancellationToken = default);

    /// <summary>Indica si es favorito del usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> IsFavoriteAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Fichas guardadas por el usuario (estado del corazón en las tarjetas), hasta las 1000 más recientes.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlySet<Guid>> GetFavoriteIdsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Lista los favoritos del usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="kind">Tipo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="FavoriteListDto"/>).</returns>
    Task<FavoriteListDto> ListAsync(Guid userId, int page, ListingKind? kind = null, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IFavoriteService"/>.</summary>
/// <param name="favorites">Dependencia <see cref="IFavoriteRepository"/>.</param>
/// <param name="businesses">Dependencia <see cref="IBusinessRepository"/>.</param>
/// <param name="directory">Dependencia <see cref="IDirectoryService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class FavoriteService(
    IFavoriteRepository favorites,
    IBusinessRepository businesses,
    IDirectoryService directory,
    IUnitOfWork unitOfWork,
    IClock clock) : IFavoriteService
{
    private readonly IFavoriteRepository _favorites = favorites ?? throw new ArgumentNullException(nameof(favorites));
    private readonly IBusinessRepository _businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
    private readonly IDirectoryService _directory = directory ?? throw new ArgumentNullException(nameof(directory));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public async Task<Result<FavoriteToggleResult>> SetAsync(Guid userId, Guid businessId, bool favorite, CancellationToken cancellationToken = default)
    {
        var business = await _businesses.FindAsync(businessId, cancellationToken).ConfigureAwait(false);
        if (business is null || business.Status != BusinessStatus.Published)
        {
            return Result<FavoriteToggleResult>.NotFound();
        }

        var existing = await _favorites.FindAsync(userId, businessId, cancellationToken).ConfigureAwait(false);
        if (favorite && existing is null)
        {
            _favorites.Add(new Favorite { UserId = userId, BusinessId = businessId, CreatedAt = _clock.UtcNow });
        }
        else if (!favorite && existing is not null)
        {
            _favorites.Remove(existing);
        }
        else
        {
            return Result.Success(new FavoriteToggleResult(favorite, business.FavoriteCount));
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is UniqueConstraintException or ConcurrencyConflictException)
        {
            // Doble clic o dos pestañas: otra petición ya guardó (o ya quitó) el mismo favorito.
            // El resultado deseado ya es el estado actual, así que la operación es idempotente.
        }

        var count = await _businesses.RecalculateFavoritesAsync(businessId, cancellationToken).ConfigureAwait(false);
        return Result.Success(new FavoriteToggleResult(favorite, count));
    }

    /// <inheritdoc />
    public async Task<bool> IsFavoriteAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default) =>
        await _favorites.FindAsync(userId, businessId, cancellationToken).ConfigureAwait(false) is not null;

    /// <inheritdoc />
    public async Task<IReadOnlySet<Guid>> GetFavoriteIdsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        (await _favorites.ListAllBusinessIdsAsync(userId, 1000, cancellationToken).ConfigureAwait(false)).ToHashSet();

    /// <inheritdoc />
    public async Task<FavoriteListDto> ListAsync(Guid userId, int page, ListingKind? kind = null, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 20);
        var ids = await _favorites.ListBusinessIdsAsync(userId, p, size, cancellationToken, kind).ConfigureAwait(false);
        var cards = await _directory.GetCardsAsync(ids.Items, cancellationToken).ConfigureAwait(false);
        var counts = await _favorites.CountByKindAsync(userId, cancellationToken).ConfigureAwait(false);
        return new FavoriteListDto(new PagedResult<BusinessCardDto>(cards, ids.Page, ids.PageSize, ids.TotalCount), kind,
            counts.GetValueOrDefault(ListingKind.Business), counts.GetValueOrDefault(ListingKind.Place));
    }
}
