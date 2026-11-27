namespace LocalBusinessDirectory.Application.Common;

/// <summary>Operaciones básicas de persistencia para una entidad.</summary>
public interface IRepository<T> where T : class
{
    void Add(T entity);
    void Remove(T entity);
}
