namespace LocalBusinessDirectory.Domain.Common;

/// <summary>Entidad con identificador UUID v7 (ordenable por tiempo).</summary>
public abstract class Entity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
}

/// <summary>Entidades cuyas marcas de tiempo gestiona el interceptor de auditoría.</summary>
public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}

/// <summary>Entidades con borrado lógico (filtro global en EF Core).</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
}
