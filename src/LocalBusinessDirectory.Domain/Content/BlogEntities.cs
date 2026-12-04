using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Content;

/// <summary>
/// Artículo del blog. La fuente es un archivo Markdown con front matter (<c>posts/{año}/MM-DD-slug.md</c>); esta fila
/// es su índice: metadatos, HTML ya renderizado y el vector de búsqueda. El indexador la reemplaza cuando cambia la
/// huella (<see cref="ContentHash"/>) del archivo, así las páginas y la búsqueda nunca leen el disco.
/// </summary>
public sealed class BlogPost : Entity, IAuditable
{
    /// <summary>Longitud máxima del título.</summary>
    public const int MaxTitleLength = 200;

    /// <summary>Longitud máxima de la descripción.</summary>
    public const int MaxDescriptionLength = 400;

    /// <summary>Longitud máxima del slug.</summary>
    public const int MaxSlugLength = 160;

    /// <summary>Slug de la dirección pública.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Ruta relativa del archivo fuente (separador <c>/</c>), p. ej. <c>posts/2026/11-29-mi-post.md</c>.</summary>
    public string SourcePath { get; set; } = string.Empty;

    /// <summary>SHA-256 del archivo + los valores de los marcadores + la versión del renderizador.</summary>
    public string ContentHash { get; set; } = string.Empty;

    /// <summary>Título.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Día de publicación (hora de Colombia). Si es futuro, el artículo queda programado.</summary>
    public DateOnly PublishedOn { get; set; }

    /// <summary>Última revisión importante (front matter <c>updated</c>).</summary>
    public DateOnly? UpdatedOn { get; set; }

    /// <summary>Qué cambió en la última revisión (front matter <c>updateNote</c>).</summary>
    public string? UpdateNote { get; set; }

    /// <summary>Identificador de la categoría.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Categoría.</summary>
    public BlogCategory? Category { get; set; }

    /// <summary>Autor con perfil propio; null si el post firma solo con texto (<see cref="AuthorName"/>).</summary>
    public Guid? AuthorId { get; set; }

    /// <summary>Autor.</summary>
    public BlogAuthor? Author { get; set; }

    /// <summary>Nombre del autor.</summary>
    public string AuthorName { get; set; } = string.Empty;

    /// <summary>Imagen principal.</summary>
    public string? HeroImage { get; set; }

    /// <summary>Imagen en miniatura.</summary>
    public string? ThumbnailImage { get; set; }

    /// <summary>Texto alternativo de la imagen.</summary>
    public string? ImageAlt { get; set; }

    /// <summary>Oculta el llamado a la acción final (front matter <c>hideCta</c>).</summary>
    public bool HideCta { get; set; }

    /// <summary>Cuerpo Markdown con los marcadores ya reemplazados (versión <c>.md</c> del post).</summary>
    public string Markdown { get; set; } = string.Empty;

    /// <summary>Contenido HTML.</summary>
    public string Html { get; set; } = string.Empty;

    /// <summary>Texto plano del cuerpo: alimenta el vector de búsqueda.</summary>
    public string PlainText { get; set; } = string.Empty;

    /// <summary>Categoría y etiquetas en texto, para que la búsqueda también las encuentre (peso B).</summary>
    public string SearchKeywords { get; set; } = string.Empty;

    /// <summary>Índice del artículo (títulos de nivel 2 y 3) serializado en JSON.</summary>
    public string TocJson { get; set; } = "[]";

    /// <summary>Cantidad de palabras.</summary>
    public int WordCount { get; set; }

    /// <summary>Minutos de lectura.</summary>
    public int ReadingMinutes { get; set; }

    /// <summary>Si contiene bloques de código.</summary>
    public bool HasCode { get; set; }

    /// <summary>Momento de indexación (UTC).</summary>
    public DateTime IndexedAt { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTime UpdatedAt { get; set; }

    /// <summary>Etiquetas.</summary>
    public List<BlogPostTag> Tags { get; set; } = [];

    /// <summary>Hay una revisión posterior al día de publicación.</summary>
    public bool WasUpdated => UpdatedOn is { } updated && updated > PublishedOn;

    /// <summary>Última modificación (UTC).</summary>
    public DateOnly LastModified => WasUpdated ? UpdatedOn!.Value : PublishedOn;
}

/// <summary>Categoría del blog.</summary>
public sealed class BlogCategory : Entity
{
    /// <summary>Slug de la dirección pública.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;
}

/// <summary>Etiqueta del blog.</summary>
public sealed class BlogTag : Entity
{
    /// <summary>Slug de la dirección pública.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;
}

/// <summary>Relación entre un artículo y una etiqueta.</summary>
public sealed class BlogPostTag
{
    /// <summary>Identificador del artículo.</summary>
    public Guid PostId { get; set; }

    /// <summary>Identificador de la etiqueta.</summary>
    public Guid TagId { get; set; }

    /// <summary>Etiqueta.</summary>
    public BlogTag? Tag { get; set; }
}

/// <summary>Persona que firma artículos. Fuente: <c>authors/{slug}.md</c> (front matter + biografía).</summary>
public sealed class BlogAuthor : Entity
{
    /// <summary>Slug de la dirección pública.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Cargo.</summary>
    public string JobTitle { get; set; } = string.Empty;

    /// <summary>Biografía.</summary>
    public string Bio { get; set; } = string.Empty;

    /// <summary>Imagen.</summary>
    public string? Image { get; set; }

    /// <summary>Perfiles públicos (<c>[{"label","url"}]</c>) serializados en JSON.</summary>
    public string LinksJson { get; set; } = "[]";

    /// <summary>Huella del contenido.</summary>
    public string ContentHash { get; set; } = string.Empty;
}
