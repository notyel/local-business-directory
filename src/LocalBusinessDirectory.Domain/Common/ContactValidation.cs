namespace LocalBusinessDirectory.Domain.Common;

/// <summary>Validación y normalización de números telefónicos colombianos (plan de numeración CRC 2021).</summary>
public static class ColombianPhone
{
    /// <summary>
    /// Acepta celulares (3xx xxx xxxx) y fijos (60X xxx xxxx), con o sin indicativo +57.
    /// Devuelve el número en formato E.164 (+57XXXXXXXXXX).
    /// </summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="e164">Número en formato E.164.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool TryNormalize(string? input, out string e164)
    {
        e164 = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.Length == 12 && digits.StartsWith("57", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }

        if (digits.Length != 10)
        {
            return false;
        }

        var isMobile = digits[0] == '3';
        var isLandline = digits.StartsWith("60", StringComparison.Ordinal) && digits[2] is >= '1' and <= '8';
        if (!isMobile && !isLandline)
        {
            return false;
        }

        e164 = "+57" + digits;
        return true;
    }

    /// <summary>Indica si el número es celular.</summary>
    /// <param name="e164">Número en formato E.164.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool IsMobile(string e164) => e164.StartsWith("+573", StringComparison.Ordinal);

    /// <summary>Formato legible: +57 300 123 4567 / +57 605 123 4567.</summary>
    /// <param name="e164">Número en formato E.164.</param>
    /// <returns>El texto resultante.</returns>
    public static string Format(string e164)
    {
        if (e164.Length != 13)
        {
            return e164;
        }

        var n = e164[3..];
        return $"+57 {n[..3]} {n[3..6]} {n[6..]}";
    }
}

/// <summary>Validación de direcciones web.</summary>
public static class WebUrl
{
    /// <summary>Valida y normaliza una dirección web.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="url">Dirección web.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool TryNormalize(string? input, out string url)
    {
        url = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var candidate = input.Trim();
        if (!candidate.Contains("://", StringComparison.Ordinal))
        {
            candidate = "https://" + candidate;
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            !uri.Host.Contains('.') || candidate.Length > 300)
        {
            return false;
        }

        url = uri.ToString();
        return true;
    }

    /// <summary>Valida que la URL pertenezca a uno de los dominios permitidos (o sus subdominios).</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="domains">Dominios permitidos.</param>
    /// <param name="url">Dirección web.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool TryNormalizeForDomains(string? input, IReadOnlyCollection<string> domains, out string url)
    {
        if (!TryNormalize(input, out url))
        {
            return false;
        }

        var host = new Uri(url).Host.ToLowerInvariant();
        var ok = domains.Any(d => host == d || host.EndsWith("." + d, StringComparison.Ordinal));
        if (!ok)
        {
            url = string.Empty;
        }

        return ok;
    }

    /// <summary>Dominios de Facebook.</summary>
    public static readonly string[] FacebookDomains = ["facebook.com", "fb.com"];

    /// <summary>Dominios de Instagram.</summary>
    public static readonly string[] InstagramDomains = ["instagram.com"];

    /// <summary>Dominios de TikTok.</summary>
    public static readonly string[] TikTokDomains = ["tiktok.com"];

    /// <summary>Dominios de X.</summary>
    public static readonly string[] XDomains = ["x.com", "twitter.com"];

    /// <summary>Dominios de YouTube.</summary>
    public static readonly string[] YouTubeDomains = ["youtube.com", "youtu.be"];
}
