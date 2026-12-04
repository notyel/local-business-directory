using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Content;

namespace LocalBusinessDirectory.Web.Models;

/// <summary>Portada, categoría, etiqueta, autor y resultados de búsqueda del blog: todos son un listado de artículos.</summary>
public sealed class BlogListViewModel
{
    /// <summary>Título.</summary>
    public required string Heading { get; init; }

    /// <summary>Introducción.</summary>
    public string? Intro { get; init; }

    /// <summary>Texto breve sobre el título.</summary>
    public string Eyebrow { get; init; } = "Blog";

    /// <summary>Artículos.</summary>
    public required PagedResult<BlogPostSummary> Posts { get; init; }

    /// <summary>Construye la dirección de cada página.</summary>
    public required Func<int, string> PageUrl { get; init; }

    /// <summary>Categorías.</summary>
    public IReadOnlyList<BlogTerm> Categories { get; init; } = [];

    /// <summary>Etiquetas.</summary>
    public IReadOnlyList<BlogTerm> Tags { get; init; } = [];

    /// <summary>Categoría seleccionada.</summary>
    public string? ActiveCategory { get; init; }

    /// <summary>Texto buscado.</summary>
    public string? Query { get; init; }

    /// <summary>La búsqueda no encontró coincidencias exactas y se muestran títulos parecidos.</summary>
    public bool IsFuzzy { get; init; }

    /// <summary>En la primera página de la portada, el artículo más reciente va destacado arriba.</summary>
    public bool FeatureFirst { get; init; }

    /// <summary>Autor.</summary>
    public BlogAuthorDto? Author { get; init; }

    /// <summary>Ruta de navegación.</summary>
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = [];
}

/// <summary>Modelo de la página de un artículo.</summary>
public sealed class BlogPostViewModel
{
    /// <summary>Artículo.</summary>
    public required BlogPostDetail Post { get; init; }

    /// <summary>Dirección absoluta.</summary>
    public required string AbsoluteUrl { get; init; }

    /// <summary>Ruta de navegación.</summary>
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = [];
}
