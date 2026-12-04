using System.Security.Cryptography;
using LocalBusinessDirectory.Application.Common;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Web.Infrastructure;

public sealed class AppOptions
{
    public const string SectionName = "App";

    /// <summary>URL pública absoluta (p. ej. https://directorio.co) usada en correos y SEO.</summary>
    public string BaseUrl { get; set; } = "https://localhost:5001";
    public string SiteName { get; set; } = "Nayuba";
}

/// <summary>
/// Datos del responsable del tratamiento y del prestador del servicio que exigen la Ley 1581 de 2012 y la Ley 1480 de
/// 2011. Se muestran en los términos de uso y en la política de datos (sección <c>Legal</c> de appsettings).
/// </summary>
public sealed class LegalOptions
{
    public const string SectionName = "Legal";

    public string ResponsibleName { get; set; } = string.Empty;

    /// <summary>"persona natural" o "persona jurídica".</summary>
    public string ResponsibleType { get; set; } = "persona natural";
    public string DocumentId { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    /// <summary>Fecha de la última actualización de los documentos legales (aaaa-mm-dd).</summary>
    public string LastUpdated { get; set; } = "2026-11-28";

    public static string OrPending(string? value, string what) => string.IsNullOrWhiteSpace(value) ? $"[pendiente: {what}]" : value;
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
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IOptions<GoogleMapsOptions> maps, IWebHostEnvironment environment)
{
    // En desarrollo, Visual Studio inyecta BrowserLink y la recarga automática (_framework/aspnetcore-browser-refresh.js)
    // sin el nonce: sin 'strict-dynamic' basta 'self' para permitirlos, y conectan por WebSocket a localhost.
    private readonly bool isDevelopment = environment.IsDevelopment();

    public const string NonceKey = "csp-nonce";

    public Task InvokeAsync(HttpContext context)
    {
        // Las páginas de error (UseStatusCodePagesWithReExecute / UseExceptionHandler) vuelven a pasar por aquí con el
        // mismo HttpContext. Un nonce nuevo no llegaría a la cabecera (ya la fija el OnStarting de la primera pasada) y
        // la CSP bloquearía los scripts de la página de error: se conserva el de la primera pasada.
        if (context.Items.ContainsKey(NonceKey))
        {
            return next(context);
        }

        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        context.Items[NonceKey] = nonce;

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers.XFrameOptions = "DENY";
            // Chrome desactiva 'unload' por defecto y Browser Link (solo desarrollo) lo usa: se permite allí para no
            // llenar la consola de avisos "Permissions policy violation: unload".
            headers["Permissions-Policy"] = isDevelopment
                ? "geolocation=(self), camera=(), microphone=(), payment=(), unload=(self)"
                : "geolocation=(self), camera=(), microphone=(), payment=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin-allow-popups";

            var google = maps.Value.Enabled
                ? " https://*.googleapis.com https://*.gstatic.com https://*.google.com https://*.ggpht.com https://*.googleusercontent.com"
                : string.Empty;
            headers.ContentSecurityPolicy = string.Join("; ",
                "default-src 'self'",
                isDevelopment
                    ? $"script-src 'self' 'nonce-{nonce}' https:"
                    : $"script-src 'self' 'nonce-{nonce}' 'strict-dynamic' https:",
                $"style-src 'self' 'unsafe-inline'{(maps.Value.Enabled ? " https://fonts.googleapis.com" : string.Empty)}",
                $"img-src 'self' data: blob:{google}",
                $"font-src 'self'{(maps.Value.Enabled ? " https://fonts.gstatic.com" : string.Empty)}",
                $"connect-src 'self'{google}{(isDevelopment ? " http://localhost:* https://localhost:* ws://localhost:* wss://localhost:*" : string.Empty)}",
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

/// <summary>Marcadores del sitio para los artículos del blog: <c>{{sitio.nombre}}</c> y <c>{{sitio.url}}</c>.</summary>
public sealed class SiteBlogTokenProvider(IOptions<AppOptions> options) : LocalBusinessDirectory.Application.Content.IBlogTokenProvider
{
    public Task<IReadOnlyDictionary<string, string>> GetTokensAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["sitio.nombre"] = options.Value.SiteName,
            ["sitio.url"] = options.Value.BaseUrl.TrimEnd('/')
        });
}
