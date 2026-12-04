namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Agrupa las hojas de estilo de cada vista en un solo archivo.</summary>
public interface ICssBundles
{
    /// <summary>Obtiene la dirección del grupo formado por las hojas indicadas.</summary>
    /// <param name="paths">Rutas de las hojas dentro de <c>wwwroot</c>.</param>
    /// <returns>Dirección del archivo agrupado.</returns>
    string GetUrl(IReadOnlyList<string> paths);

    /// <summary>Busca el contenido de un grupo ya construido.</summary>
    /// <param name="hash">Huella que identifica el grupo.</param>
    /// <param name="content">Contenido del grupo.</param>
    /// <returns><c>true</c> si el grupo existe.</returns>
    bool TryGetContent(string hash, out byte[] content);
}
