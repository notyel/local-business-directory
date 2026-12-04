namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Favoritos del usuario de la petición actual.</summary>
public interface IUserFavorites
{
    /// <summary>Indica si hay un usuario con sesión iniciada.</summary>
    bool IsAuthenticated { get; }

    /// <summary>Indica si un negocio está entre los favoritos.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <returns><c>true</c> si el usuario lo marcó como favorito.</returns>
    Task<bool> ContainsAsync(Guid businessId);
}
