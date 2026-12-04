using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Datos estructurados schema.org (JSON-LD). Quita las propiedades nulas y las listas u objetos vacíos —
/// <c>JsonIgnoreCondition.WhenWritingNull</c> no aplica a los valores de un diccionario— para no publicar
/// <c>"image": null</c> o <c>"aggregateRating": null</c>, que Google marca como errores.
/// </summary>
public static class JsonLd
{
    /// <summary>Convierte los datos estructurados a JSON-LD.</summary>
    /// <param name="data">Datos.</param>
    /// <returns>El texto resultante.</returns>
    public static string Serialize(object data)
    {
        var node = JsonSerializer.SerializeToNode(data);
        return Prune(node)?.ToJsonString() ?? "{}";
    }

    /// <summary>
    /// Escribe el bloque <c>&lt;script type="application/ld+json"&gt;</c> con el nonce de la CSP. Se arma a mano para que
    /// el tipo salga literal (Razor lo codificaba como <c>ld&amp;#x2B;json</c>, que algunos lectores no reconocen).
    /// </summary>
    /// <param name="html">Contenido HTML.</param>
    /// <param name="data">Datos.</param>
    /// <returns>Los datos solicitados (<see cref="IHtmlContent"/>).</returns>
    public static IHtmlContent JsonLdScript(this IHtmlHelper html, object data) =>
        new HtmlString($"<script type=\"application/ld+json\" nonce=\"{html.ViewContext.HttpContext.CspNonce()}\">{Serialize(data)}</script>");

    private static JsonNode? Prune(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var key in obj.Select(p => p.Key).ToList())
                {
                    if (Prune(obj[key]) is null) obj.Remove(key);
                }
                return obj.Count == 0 || obj.All(p => p.Key.StartsWith('@')) && !obj.ContainsKey("@id") ? null : obj;
            case JsonArray array:
                for (var i = array.Count - 1; i >= 0; i--)
                {
                    if (Prune(array[i]) is null) array.RemoveAt(i);
                }
                return array.Count == 0 ? null : array;
            case JsonValue value when value.TryGetValue(out string? s) && string.IsNullOrWhiteSpace(s):
                return null;
            default:
                return node;
        }
    }
}
