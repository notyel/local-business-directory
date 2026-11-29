using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.FileProviders;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Mapa de importación (<c>&lt;script type="importmap"&gt;</c>) que añade la versión (<c>?v=hash</c>) a cada módulo de
/// <c>wwwroot/js</c>. <c>app.js</c> ya se carga versionado, pero sus <c>import './core/ui.js'</c> no: sin este mapa el
/// navegador seguía usando módulos viejos de su caché después de cambiarlos.
/// </summary>
public sealed class ScriptImportMap(IWebHostEnvironment environment, IFileVersionProvider versions, IMemoryCache cache)
{
    private const string Folder = "js";

    public string Build(PathString pathBase) =>
        cache.GetOrCreate(("importmap", pathBase.Value), entry =>
        {
            // Se recalcula cuando cambia cualquier módulo (en desarrollo, al editar; en producción, al desplegar).
            entry.AddExpirationToken(environment.WebRootFileProvider.Watch($"{Folder}/**/*.js"));
            var imports = new SortedDictionary<string, string>(StringComparer.Ordinal);
            Collect(environment.WebRootFileProvider, Folder, pathBase, imports);
            return JsonSerializer.Serialize(new { imports });
        })!;

    private void Collect(IFileProvider provider, string folder, PathString pathBase, IDictionary<string, string> imports)
    {
        foreach (var item in provider.GetDirectoryContents(folder))
        {
            var relative = $"{folder}/{item.Name}";
            if (item.IsDirectory)
            {
                Collect(provider, relative, pathBase, imports);
            }
            else if (item.Name.EndsWith(".js", StringComparison.OrdinalIgnoreCase))
            {
                var path = "/" + relative;
                imports[pathBase + path] = pathBase + versions.AddFileVersionToPath(pathBase, path);
            }
        }
    }
}
