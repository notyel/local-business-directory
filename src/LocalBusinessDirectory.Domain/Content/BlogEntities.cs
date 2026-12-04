using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Content;

/// <summary>
/// Artículo del blog. La fuente es un archivo Markdown con front matter (<c>posts/{año}/MM-DD-slug.md</c>); esta fila
/// es su índice: metadatos, HTML ya renderizado y el vector de búsqueda. El indexador la reemplaza cuando cambia la
/// huella (<see cref="ContentHash"/>) del archivo, así las páginas y la búsqueda nunca leen el disco.
/// </summary>
public sealed class BlogPost : Entity, IAuditable
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 400;
    public const int MaxSlugLength = 160;

    public string Slug { get; set; } = string.Empty;

    /// <summary>Ruta relativa del archivo fuente (separador <c>/</c>), p. ej. <c>posts/2026/11-29-mi-post.md</c>.</summary>
    public string SourcePath { get; set; } = string.Empty;

    /// <summary>SHA-256 del archivo + los valores de los marcadores + la versión del renderizador.</summary>
    public string ContentHash { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Día de publicación (hora de Colombia). Si es futuro, el artículo queda programado.</summary>
    public DateOnly PublishedOn { get; set; }

    /// <summary>Última revisión importante (front matter <c>updated</c>).</summary>
    public DateOnly? UpdatedOn { get; set; }

    /// <summary>Qué cambió en la última revisión (front matter <c>updateNote</c>).</summary>
    public string? UpdateNote { get; set; }

    public Guid? CategoryId { get; set; }
    public BlogCategory? Category { get; set; }

    /// <summary>Autor con perfil propio; null si el post firma solo con texto (<see cref="AuthorName"/>).</summary>
    public Guid? AuthorId { get; set; }
    public BlogAuthor? Author { get; set; }

    public string AuthorName { get; set; } = string.Empty;

    public string? HeroImage { get; set; }
    public string? ThumbnailImage { get; set; }
    public string? ImageAlt { get; set; }

    /// <summary>Oculta el llamado a la acción final (front matter <c>hideCta</c>).</summary>
    public bool HideCta { get; set; }

    /// <summary>Cuerpo Markdown con los marcadores ya reemplazados (versión <c>.md</c> del post).</summary>
    public string Markdown { get; set; } = string.Empty;

    public string Html { get; set; } = string.Empty;

    /// <summary>Texto plano del cuerpo: alimenta el vector de búsqueda.</summary>
    public string PlainText { get; set; } = string.Empty;

    /// <summary>Categoría y etiquetas en texto, para que la búsqueda también las encuentre (peso B).</summary>
    public string SearchKeywords { get; set; } = string.Empty;

    /// <summary>Índice del artículo (títulos de nivel 2 y 3) serializado en JSON.</summary>
    public string TocJson { get; set; } = "[]";

    public int WordCount { get; set; }
    public int ReadingMinutes { get; set; }
    public bool HasCode { get; set; }

    public DateTime IndexedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<BlogPostTag> Tags { get; set; } = [];

    /// <summary>Hay una revisión posterior al día de publicación.</summary>
    public bool WasUpdated => UpdatedOn is { } updated && updated > PublishedOn;

    public DateOnly LastModified => WasUpdated ? UpdatedOn!.Value : PublishedOn;
}

public sealed class BlogCategory : Entity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public sealed class BlogTag : Entity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public sealed class BlogPostTag
{
    public Guid PostId { get; set; }
    public Guid TagId { get; set; }
    public BlogTag? Tag { get; set; }
}

/// <summary>Persona que firma artículos. Fuente: <c>authors/{slug}.md</c> (front matter + biografía).</summary>
public sealed class BlogAuthor : Entity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string? Image { get; set; }

    /// <summary>Perfiles públicos (<c>[{"label","url"}]</c>) serializados en JSON.</summary>
    public string LinksJson { get; set; } = "[]";

    public string ContentHash { get; set; } = string.Empty;
}
