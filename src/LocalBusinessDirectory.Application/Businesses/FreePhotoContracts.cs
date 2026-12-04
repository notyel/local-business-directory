using System.Net;
using System.Text.RegularExpressions;

namespace LocalBusinessDirectory.Application.Businesses;

/// <summary>
/// Foto con licencia libre encontrada en un banco público (Wikimedia Commons). <see cref="Id"/> es el nombre del
/// archivo en el banco ("File:…"): al importar, el servidor vuelve a consultar sus datos con ese nombre y nunca
/// confía en URL, autor o licencia enviados por el formulario.
/// </summary>
/// <param name="Id">Identificador.</param>
/// <param name="Title">Título.</param>
/// <param name="ThumbnailUrl">Dirección de la miniatura.</param>
/// <param name="ImageUrl">Dirección de la imagen.</param>
/// <param name="Width">Ancho en píxeles.</param>
/// <param name="Height">Alto en píxeles.</param>
/// <param name="Author">Autor.</param>
/// <param name="License">Licencia de la foto.</param>
/// <param name="LicenseUrl">Dirección de la licencia.</param>
/// <param name="SourcePageUrl">Página de origen de la foto.</param>
/// <param name="Provider">Proveedor.</param>
public sealed record FreePhotoCandidate(
    string Id,
    string Title,
    string ThumbnailUrl,
    string ImageUrl,
    int Width,
    int Height,
    string Author,
    string License,
    string? LicenseUrl,
    string SourcePageUrl,
    string Provider)
{
    /// <summary>Línea de créditos que exige la licencia: autor, licencia y banco de origen.</summary>
    public string Credit => FreePhotoText.Credit(Author, License, Provider);

    /// <summary>Leyenda sugerida a partir del nombre del archivo.</summary>
    public string Caption => FreePhotoText.CaptionFromTitle(Title);

    /// <summary>Solo se importan licencias que permiten uso comercial con atribución.</summary>
    public bool IsLicenseAllowed => FreePhotoText.IsAllowedLicense(License);
}

/// <summary>Banco de fotos con licencia libre consultado desde la galería de los lugares de interés.</summary>
public interface IFreePhotoSource
{
    /// <summary>Busca por texto y, si hay coordenadas, también por cercanía (fotos tomadas en el lugar).</summary>
    /// <param name="query">Consulta.</param>
    /// <param name="latitude">Latitud.</param>
    /// <param name="longitude">Longitud.</param>
    /// <param name="limit">Máximo de resultados.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<FreePhotoCandidate>> SearchAsync(string query, double? latitude, double? longitude, int limit, CancellationToken cancellationToken = default);

    /// <summary>Datos actuales de varios archivos en una sola consulta; los que no existen no aparecen.</summary>
    /// <param name="ids">Identificadores.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<FreePhotoCandidate>> GetManyAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default);

    /// <summary>Descarga la imagen redimensionada de un candidato (solo desde el host oficial del banco).</summary>
    /// <param name="candidate">Foto candidata.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<Stream?> DownloadAsync(FreePhotoCandidate candidate, CancellationToken cancellationToken = default);
}

/// <summary>Resultado de buscar fotos libres.</summary>
/// <param name="Query">Texto buscado.</param>
/// <param name="Candidates">Fotos candidatas.</param>
/// <param name="Error">Error.</param>
public sealed record FreePhotoSearchResult(string Query, IReadOnlyList<FreePhotoCandidate> Candidates, string? Error = null);

/// <summary>Resultado de importar fotos libres.</summary>
/// <param name="Imported">Fotos importadas.</param>
/// <param name="Skipped">Elementos omitidos, con su motivo.</param>
public sealed record FreePhotoImportResult(int Imported, IReadOnlyList<string> Skipped);

/// <summary>Textos y reglas de las fotos libres.</summary>
public static partial class FreePhotoText
{
    /// <summary>Máximo de fotos por importación.</summary>
    public const int MaxImportPerRequest = 12;

    /// <summary>Construye el crédito de la foto.</summary>
    /// <param name="author">Autor.</param>
    /// <param name="license">Licencia.</param>
    /// <param name="provider">Proveedor externo.</param>
    /// <returns>El texto resultante.</returns>
    public static string Credit(string author, string license, string provider)
    {
        var text = $"{author} · {license} · {provider}";
        return text.Length > Domain.Businesses.BusinessImage.MaxCreditLength ? text[..Domain.Businesses.BusinessImage.MaxCreditLength] : text;
    }

    /// <summary>"File:Castillo San Felipe de Barajas, Cartagena 07.jpg" → "Castillo San Felipe de Barajas, Cartagena".</summary>
    /// <param name="title">Título.</param>
    /// <returns>El texto resultante.</returns>
    public static string CaptionFromTitle(string title)
    {
        var name = title.StartsWith("File:", StringComparison.OrdinalIgnoreCase) ? title[5..] : title;
        name = Path.GetFileNameWithoutExtension(name).Replace('_', ' ');
        name = TrailingNumber().Replace(name, string.Empty).Trim(' ', '-', ',', '.');
        name = Spaces().Replace(name, " ");
        return name.Length > 150 ? name[..150].TrimEnd() : name;
    }

    /// <summary>Texto plano a partir del HTML de los metadatos (el autor suele venir como enlace).</summary>
    /// <param name="html">Contenido HTML.</param>
    /// <returns>El texto resultante.</returns>
    public static string PlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var text = WebUtility.HtmlDecode(Tags().Replace(html, " "));
        return Spaces().Replace(text, " ").Trim();
    }

    /// <summary>Dominio público, CC0, CC BY y CC BY-SA (sin cláusulas NC ni ND).</summary>
    /// <param name="license">Licencia.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool IsAllowedLicense(string? license)
    {
        if (string.IsNullOrWhiteSpace(license))
        {
            return false;
        }

        var l = license.Trim().ToUpperInvariant();
        if (NonCommercialOrNoDerivatives().IsMatch(l))
        {
            return false;
        }

        return l is "CC0" or "PUBLIC DOMAIN" or "PD" || l.StartsWith("PD-", StringComparison.Ordinal) || l.StartsWith("CC0", StringComparison.Ordinal)
               || l.StartsWith("CC BY ", StringComparison.Ordinal) || l.StartsWith("CC BY-SA", StringComparison.Ordinal) || l == "CC BY";
    }

    [GeneratedRegex(@"(?:[\s_-]*\(?\d{1,12}\)?)+$")]
    private static partial Regex TrailingNumber();

    [GeneratedRegex(@"\b(NC|ND)\b")]
    private static partial Regex NonCommercialOrNoDerivatives();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();
}
