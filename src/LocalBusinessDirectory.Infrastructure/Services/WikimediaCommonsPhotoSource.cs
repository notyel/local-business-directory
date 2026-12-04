using System.Globalization;
using System.Text.Json;
using LocalBusinessDirectory.Application.Businesses;

namespace LocalBusinessDirectory.Infrastructure.Services;

/// <summary>
/// Fotos con licencia libre de Wikimedia Commons (API pública de MediaWiki, sin clave). Busca por texto y por
/// coordenadas, devuelve autor y licencia de cada archivo y descarga solo miniaturas servidas por los hosts de
/// medios de Wikimedia (upload.wikimedia.org y thumb.wikimedia.org) en JPEG, PNG o WebP.
/// </summary>
/// <param name="http">Contexto HTTP.</param>
public sealed class WikimediaCommonsPhotoSource(HttpClient http) : IFreePhotoSource
{
    private readonly HttpClient _http = http ?? throw new ArgumentNullException(nameof(http));

    /// <summary>Dirección de la API.</summary>
    public const string ApiUrl = "https://commons.wikimedia.org/w/api.php";

    /// <summary>Proveedor.</summary>
    public const string Provider = "Wikimedia Commons";
    private static readonly string[] MediaHosts = ["upload.wikimedia.org", "thumb.wikimedia.org"];

    /// <summary>Ancho de la imagen importada y de la vista previa (pasos de miniatura estándar de Wikimedia).</summary>
    private const int ImportWidth = 1280;
    private const int PreviewWidth = 330;
    private const int MinWidth = 800;

    private static readonly HashSet<string> AllowedMimes = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp" };

    /// <inheritdoc />
    public async Task<IReadOnlyList<FreePhotoCandidate>> SearchAsync(string query, double? latitude, double? longitude, int limit, CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 50);
        var byText = await QueryAsync(new Dictionary<string, string>
        {
            ["generator"] = "search",
            ["gsrnamespace"] = "6",
            ["gsrlimit"] = limit.ToString(CultureInfo.InvariantCulture),
            ["gsrsearch"] = $"{query} filetype:bitmap"
        }, cancellationToken).ConfigureAwait(false);

        var results = byText.ToList();
        if (latitude is not null && longitude is not null)
        {
            var byLocation = await QueryAsync(new Dictionary<string, string>
            {
                ["generator"] = "geosearch",
                ["ggsnamespace"] = "6",
                ["ggsradius"] = "400",
                ["ggslimit"] = limit.ToString(CultureInfo.InvariantCulture),
                ["ggscoord"] = string.Create(CultureInfo.InvariantCulture, $"{latitude.Value}|{longitude.Value}")
            }, cancellationToken).ConfigureAwait(false);
            results.AddRange(byLocation);
        }

        return results.DistinctBy(c => c.Id, StringComparer.Ordinal).Take(limit).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FreePhotoCandidate>> GetManyAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default)
    {
        // Una sola consulta por lote (la API admite hasta 50 títulos): Commons limita la frecuencia de peticiones.
        var valid = ids.Where(id => id.StartsWith("File:", StringComparison.Ordinal) && id.Length <= 250 && !id.Contains('|', StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal).Take(50).ToList();
        if (valid.Count == 0)
        {
            return [];
        }

        var found = await QueryAsync(new Dictionary<string, string> { ["titles"] = string.Join('|', valid) }, cancellationToken).ConfigureAwait(false);
        return found.Where(c => valid.Contains(c.Id, StringComparer.Ordinal)).ToList();
    }

    /// <inheritdoc />
    public async Task<Stream?> DownloadAsync(FreePhotoCandidate candidate, CancellationToken cancellationToken = default)
    {
        if (!IsMediaUrl(candidate.ImageUrl))
        {
            return null;
        }

        var response = await _http.GetAsync(candidate.ImageUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode || response.RequestMessage?.RequestUri is not { } final || !IsMediaUrl(final.ToString())
            || response.Content.Headers.ContentLength > ImageSignature.MaxBytes)
        {
            response.Dispose();
            return null;
        }

        return new ResponseStream(response, await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false));
    }

    private async Task<IReadOnlyList<FreePhotoCandidate>> QueryAsync(Dictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        parameters["action"] = "query";
        parameters["format"] = "json";
        parameters["formatversion"] = "2";
        parameters["prop"] = "imageinfo";
        parameters["iiprop"] = "url|size|mime|extmetadata";
        parameters["iiurlwidth"] = ImportWidth.ToString(CultureInfo.InvariantCulture);
        parameters["iiextmetadatafilter"] = "Artist|Credit|LicenseShortName|LicenseUrl";

        using var content = new FormUrlEncodedContent(parameters);
        var url = $"{ApiUrl}?{await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false)}";
        await using var stream = await _http.GetStreamAsync(url, cancellationToken).ConfigureAwait(false);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        return Parse(json.RootElement);
    }

    /// <summary>Convierte la respuesta de la API en candidatos válidos (formato, tamaño mínimo y URL del host de medios).</summary>
    /// <param name="root">Raíz.</param>
    /// <returns>Los elementos encontrados.</returns>
    public static IReadOnlyList<FreePhotoCandidate> Parse(JsonElement root)
    {
        if (!root.TryGetProperty("query", out var query) || !query.TryGetProperty("pages", out var pages) || pages.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var list = new List<(int Index, FreePhotoCandidate Candidate)>();
        foreach (var page in pages.EnumerateArray())
        {
            if (!page.TryGetProperty("imageinfo", out var infos) || infos.ValueKind != JsonValueKind.Array || infos.GetArrayLength() == 0)
            {
                continue;
            }

            var info = infos[0];
            var title = Text(page, "title");
            var mime = Text(info, "mime");
            var width = Int(info, "width");
            var height = Int(info, "height");
            var image = Text(info, "thumburl") is { Length: > 0 } thumb ? thumb : Text(info, "url");
            var pageUrl = Text(info, "descriptionurl");
            if (title.Length == 0 || !AllowedMimes.Contains(mime) || width < MinWidth || !IsMediaUrl(image) || pageUrl.Length == 0)
            {
                continue;
            }

            var meta = info.TryGetProperty("extmetadata", out var m) ? m : default;
            var author = FreePhotoText.PlainText(Meta(meta, "Artist"));
            if (author.Length == 0)
            {
                author = FreePhotoText.PlainText(Meta(meta, "Credit"));
            }

            if (author.Length > 120)
            {
                author = author[..120].TrimEnd() + "…";
            }

            var license = FreePhotoText.PlainText(Meta(meta, "LicenseShortName"));
            var preview = image.Replace($"/{ImportWidth}px-", $"/{PreviewWidth}px-", StringComparison.Ordinal);
            var (w, h) = Text(info, "thumburl").Length > 0 && Int(info, "thumbwidth") > 0 ? (Int(info, "thumbwidth"), Int(info, "thumbheight")) : (width, height);
            list.Add((Int(page, "index"), new FreePhotoCandidate(title, title, preview, image, w, h,
                author.Length == 0 ? "Autor sin identificar" : author, license, NullIfEmpty(Meta(meta, "LicenseUrl")), pageUrl, Provider)));
        }

        // La API no garantiza el orden de las páginas: se respeta la relevancia de la búsqueda (index).
        return list.OrderBy(x => x.Index).Select(x => x.Candidate).ToList();
    }

    private static bool IsMediaUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && MediaHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase);

    private static string Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;

    private static int Int(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var n) ? n : 0;

    private static string Meta(JsonElement meta, string name) =>
        meta.ValueKind == JsonValueKind.Object && meta.TryGetProperty(name, out var entry) ? Text(entry, "value") : string.Empty;

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    /// <summary>Flujo de la respuesta que libera también el <see cref="HttpResponseMessage"/> al cerrarse.</summary>
    private sealed class ResponseStream(HttpResponseMessage response, Stream inner) : Stream
    {
    private readonly HttpResponseMessage _response = response ?? throw new ArgumentNullException(nameof(response));
    private readonly Stream _inner = inner ?? throw new ArgumentNullException(nameof(inner));

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => _inner.ReadAsync(buffer, cancellationToken);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
                _response.Dispose();
            }

            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            await _inner.DisposeAsync().ConfigureAwait(false);
            _response.Dispose();
            await base.DisposeAsync().ConfigureAwait(false);
        }
    }
}
