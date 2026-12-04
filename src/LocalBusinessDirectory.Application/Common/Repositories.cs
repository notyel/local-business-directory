namespace LocalBusinessDirectory.Application.Common;

/// <summary>Operaciones básicas de persistencia para una entidad.</summary>
/// <typeparam name="T">Tipo del elemento.</typeparam>
public interface IRepository<T> where T : class
{
    /// <summary>Agrega la entidad.</summary>
    /// <param name="entity">Entidad.</param>
    void Add(T entity);

    /// <summary>Elimina la entidad.</summary>
    /// <param name="entity">Entidad.</param>
    void Remove(T entity);
}
