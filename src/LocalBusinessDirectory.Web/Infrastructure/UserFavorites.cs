using LocalBusinessDirectory.Application.Engagement;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Favoritos del usuario actual para pintar el corazón de las tarjetas. Se consultan una sola vez por petición,
/// la primera vez que una tarjeta lo pide; sin sesión no hay consulta.
/// </summary>
public sealed class UserFavorites(IHttpContextAccessor accessor, IFavoriteService favorites)
{
    private Task<IReadOnlySet<Guid>>? ids;

    public bool IsAuthenticated => accessor.HttpContext?.User.GetUserId() is not null;

    public async Task<bool> ContainsAsync(Guid businessId)
    {
        if (accessor.HttpContext is not { } http || http.User.GetUserId() is not { } userId)
        {
            return false;
        }

        ids ??= favorites.GetFavoriteIdsAsync(userId, http.RequestAborted);
        return (await ids).Contains(businessId);
    }
}
