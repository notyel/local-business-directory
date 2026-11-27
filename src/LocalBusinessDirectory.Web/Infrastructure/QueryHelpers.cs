using Microsoft.AspNetCore.Http.Extensions;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Construcción de URLs que conservan los filtros de la consulta actual.</summary>
public static class QueryHelpers
{
    public static string Replace(HttpRequest request, string key, string? value, string? path = null)
    {
        var pairs = request.Query
            // Cambiar cualquier filtro reinicia la paginación.
            .Where(q => !string.Equals(q.Key, key, StringComparison.OrdinalIgnoreCase) && !string.Equals(q.Key, "pagina", StringComparison.OrdinalIgnoreCase))
            .SelectMany(q => q.Value.Select(v => new KeyValuePair<string, string?>(q.Key, v)))
            .ToList();
        if (value is not null)
        {
            pairs.Add(new(key, value));
        }

        return Build(path ?? request.Path.Value ?? "/", pairs);
    }

    public static string Without(HttpRequest request, params string[] keys)
    {
        var pairs = request.Query
            .Where(q => !keys.Contains(q.Key, StringComparer.OrdinalIgnoreCase) && !string.Equals(q.Key, "pagina", StringComparison.OrdinalIgnoreCase))
            .SelectMany(q => q.Value.Select(v => new KeyValuePair<string, string?>(q.Key, v)))
            .ToList();
        return Build(request.Path.Value ?? "/", pairs);
    }

    private static string Build(string path, IEnumerable<KeyValuePair<string, string?>> pairs)
    {
        var query = new QueryBuilder(pairs.Where(p => !string.IsNullOrEmpty(p.Value)).Select(p => new KeyValuePair<string, string>(p.Key, p.Value!)));
        return path + query.ToQueryString();
    }
}
