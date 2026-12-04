namespace LocalBusinessDirectory.Domain.Common;

/// <summary>Entidad con identificador UUID v7 (ordenable por tiempo).</summary>
public abstract class Entity
{
    /// <summary>Identificador.</summary>
    public Guid Id { get; set; } = Guid.CreateVersion7();
}

/// <summary>Entidades cuyas marcas de tiempo gestiona el interceptor de auditoría.</summary>
public interface IAuditable
{
    /// <summary>Momento de creación (UTC).</summary>
    DateTime CreatedAt { get; set; }

    /// <summary>Última actualización (UTC).</summary>
    DateTime UpdatedAt { get; set; }
}

/// <summary>Entidades con borrado lógico (filtro global en EF Core).</summary>
public interface ISoftDeletable
{
    /// <summary>Si está eliminado.</summary>
    bool IsDeleted { get; set; }

    /// <summary>Momento de eliminación (UTC).</summary>
    DateTime? DeletedAt { get; set; }
}
