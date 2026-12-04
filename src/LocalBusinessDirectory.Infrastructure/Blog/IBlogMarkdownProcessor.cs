using LocalBusinessDirectory.Application.Content;

namespace LocalBusinessDirectory.Infrastructure.Blog;

/// <summary>Convierte los archivos Markdown del blog en artículos y autores.</summary>
public interface IBlogMarkdownProcessor
{
    /// <summary>Interpreta el archivo de un artículo.</summary>
    /// <param name="relativePath">Ruta relativa del archivo dentro del contenido del blog.</param>
    /// <param name="content">Contenido del archivo.</param>
    /// <param name="tokens">Marcadores y sus valores.</param>
    /// <param name="places">Lugares de interés que se pueden enlazar.</param>
    /// <returns>El artículo listo para guardar.</returns>
    /// <exception cref="BlogContentException">El archivo no cumple el formato del blog.</exception>
    ParsedBlogPost ParsePost(string relativePath, string content, IReadOnlyDictionary<string, string> tokens, IReadOnlyList<BlogPlaceRef>? places = null);

    /// <summary>Interpreta el archivo de un autor.</summary>
    /// <param name="relativePath">Ruta relativa del archivo dentro del contenido del blog.</param>
    /// <param name="content">Contenido del archivo.</param>
    /// <returns>El autor listo para guardar.</returns>
    /// <exception cref="BlogContentException">El archivo no cumple el formato del blog.</exception>
    ParsedBlogAuthor ParseAuthor(string relativePath, string content);
}
