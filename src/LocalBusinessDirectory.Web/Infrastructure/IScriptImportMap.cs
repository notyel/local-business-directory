namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Mapa de importación de los módulos JavaScript con su versión.</summary>
public interface IScriptImportMap
{
    /// <summary>Construye el JSON del mapa de importación.</summary>
    /// <param name="pathBase">Ruta base de la aplicación.</param>
    /// <returns>El contenido de la etiqueta <c>importmap</c>.</returns>
    string Build(PathString pathBase);
}
