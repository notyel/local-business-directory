using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Catalog;

/// <summary>Categoría del directorio.</summary>
public class Category : IAuditable
{
    /// <summary>Identificador.</summary>
    public int Id { get; set; }

    /// <summary>Identificador de la categoría padre.</summary>
    public int? ParentId { get; set; }

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Slug de la dirección pública.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string? Description { get; set; }

    /// <summary>Icono.</summary>
    public string Icon { get; set; } = "store";

    /// <summary>Posición en el orden.</summary>
    public int SortOrder { get; set; }

    /// <summary>Si está activo.</summary>
    public bool IsActive { get; set; } = true;

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTime UpdatedAt { get; set; }

    /// <summary>Categoría padre.</summary>
    public Category? Parent { get; set; }

    /// <summary>Subcategorías.</summary>
    public ICollection<Category> Children { get; set; } = new List<Category>();
}
