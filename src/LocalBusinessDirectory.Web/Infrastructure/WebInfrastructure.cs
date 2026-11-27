using System.Security.Cryptography;
using LocalBusinessDirectory.Application.Common;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Web.Infrastructure;

public sealed class AppOptions
{
    public const string SectionName = "App";

    /// <summary>URL pública absoluta (p. ej. https://directorio.co) usada en correos y SEO.</summary>
    public string BaseUrl { get; set; } = "https://localhost:5001";
    public string SiteName { get; set; } = "Directorio Comercial de Colombia";
}

public sealed class GoogleMapsOptions
{
    public const string SectionName = "GoogleMaps";

    public string? ApiKey { get; set; }
    public string MapId { get; set; } = "DEMO_MAP_ID";
    public bool Enabled => !string.IsNullOrWhiteSpace(ApiKey);
}

public sealed class AppUrls(IOptions<AppOptions> options) : IAppUrls
{
    private string Base => options.Value.BaseUrl.TrimEnd('/');

    public string Home() => Base + "/";
    public string VerifyEmail(string token) => $"{Base}/cuenta/verificar-correo?token={Uri.EscapeDataString(token)}";
    public string ResetPassword(string token) => $"{Base}/cuenta/restablecer?token={Uri.EscapeDataString(token)}";
    public string BusinessPage(string slug) => $"{Base}/negocios/{Uri.EscapeDataString(slug)}";
    public string ManageBusiness(Guid businessId) => $"{Base}/mis-negocios/{businessId}";
    public string Billing() => $"{Base}/mis-pagos";
}

/// <summary>Encabezados de seguridad y Content-Security-Policy con nonce por petición.</summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IOptions<GoogleMapsOptions> maps)
{
    public const string NonceKey = "csp-nonce";

    public Task InvokeAsync(HttpContext context)
    {
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        context.Items[NonceKey] = nonce;

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers.XFrameOptions = "DENY";
            headers["Permissions-Policy"] = "geolocation=(self), camera=(), microphone=(), payment=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin-allow-popups";

            var google = maps.Value.Enabled
                ? " https://*.googleapis.com https://*.gstatic.com https://*.google.com https://*.ggpht.com https://*.googleusercontent.com"
                : string.Empty;
            headers.ContentSecurityPolicy = string.Join("; ",
                "default-src 'self'",
                $"script-src 'self' 'nonce-{nonce}' 'strict-dynamic' https:",
                $"style-src 'self' 'unsafe-inline'{(maps.Value.Enabled ? " https://fonts.googleapis.com" : string.Empty)}",
                $"img-src 'self' data: blob:{google}",
                $"font-src 'self'{(maps.Value.Enabled ? " https://fonts.gstatic.com" : string.Empty)}",
                $"connect-src 'self'{google}",
                $"frame-src 'self'{(maps.Value.Enabled ? " https://*.google.com" : string.Empty)}",
                $"worker-src 'self' blob:",
                "object-src 'none'",
                "base-uri 'self'",
                "frame-ancestors 'none'",
                "form-action 'self' https://accounts.google.com https://login.microsoftonline.com https://login.live.com https://www.facebook.com");
            return Task.CompletedTask;
        });

        return next(context);
    }
}

public static class CspExtensions
{
    public static string CspNonce(this HttpContext context) =>
        context.Items.TryGetValue(SecurityHeadersMiddleware.NonceKey, out var value) ? (string)value! : string.Empty;
}

/// <summary>Cookie esencial con un identificador aleatorio de visitante (solo se almacena su HMAC).</summary>
public static class VisitorId
{
    public const string CookieName = "__Host-lbd.vid";

    public static string GetOrCreate(HttpContext context)
    {
        if (context.Request.Cookies.TryGetValue(CookieName, out var existing) && existing.Length is >= 16 and <= 64)
        {
            return existing;
        }

        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        context.Response.Cookies.Append(CookieName, id, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            IsEssential = true,
            MaxAge = TimeSpan.FromDays(365)
        });
        return id;
    }

    private static readonly string[] BotMarkers = ["bot", "crawler", "spider", "slurp", "facebookexternalhit", "preview", "headless", "lighthouse"];

    public static bool IsBot(HttpContext context)
    {
        var agent = context.Request.Headers.UserAgent.ToString();
        return string.IsNullOrWhiteSpace(agent) || BotMarkers.Any(m => agent.Contains(m, StringComparison.OrdinalIgnoreCase));
    }
}

public static class FlashMessages
{
    public const string Success = "flash:success";
    public const string Error = "flash:error";
}
