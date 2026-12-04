using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Content;

namespace LocalBusinessDirectory.Web.Models;

/// <summary>Portada, categoría, etiqueta, autor y resultados de búsqueda del blog: todos son un listado de artículos.</summary>
public sealed class BlogListViewModel
{
    public required string Heading { get; init; }
    public string? Intro { get; init; }
    public string Eyebrow { get; init; } = "Blog";
    public required PagedResult<BlogPostSummary> Posts { get; init; }
    public required Func<int, string> PageUrl { get; init; }
    public IReadOnlyList<BlogTerm> Categories { get; init; } = [];
    public IReadOnlyList<BlogTerm> Tags { get; init; } = [];
    public string? ActiveCategory { get; init; }
    public string? Query { get; init; }

    /// <summary>La búsqueda no encontró coincidencias exactas y se muestran títulos parecidos.</summary>
    public bool IsFuzzy { get; init; }

    /// <summary>En la primera página de la portada, el artículo más reciente va destacado arriba.</summary>
    public bool FeatureFirst { get; init; }

    public BlogAuthorDto? Author { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = [];
}

public sealed class BlogPostViewModel
{
    public required BlogPostDetail Post { get; init; }
    public required string AbsoluteUrl { get; init; }
    public IReadOnlyList<BreadcrumbItem> Breadcrumbs { get; init; } = [];
}
