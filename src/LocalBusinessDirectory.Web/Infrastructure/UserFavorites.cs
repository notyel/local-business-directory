using LocalBusinessDirectory.Application.Engagement;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Favoritos del usuario actual para pintar el corazón de las tarjetas. Se consultan una sola vez por petición,
/// la primera vez que una tarjeta lo pide; sin sesión no hay consulta.
/// </summary>
/// <param name="accessor">Dependencia <see cref="IHttpContextAccessor"/>.</param>
/// <param name="favorites">Dependencia <see cref="IFavoriteService"/>.</param>
public sealed class UserFavorites(IHttpContextAccessor accessor, IFavoriteService favorites) : IUserFavorites
{
    private readonly IHttpContextAccessor _accessor = accessor ?? throw new ArgumentNullException(nameof(accessor));
    private readonly IFavoriteService _favorites = favorites ?? throw new ArgumentNullException(nameof(favorites));

    private Task<IReadOnlySet<Guid>>? ids;

    /// <inheritdoc />
    public bool IsAuthenticated => _accessor.HttpContext?.User.GetUserId() is not null;

    /// <inheritdoc />
    public async Task<bool> ContainsAsync(Guid businessId)
    {
        if (_accessor.HttpContext is not { } http || http.User.GetUserId() is not { } userId)
        {
            return false;
        }

        ids ??= _favorites.GetFavoriteIdsAsync(userId, http.RequestAborted);
        return (await ids).Contains(businessId);
    }
}
