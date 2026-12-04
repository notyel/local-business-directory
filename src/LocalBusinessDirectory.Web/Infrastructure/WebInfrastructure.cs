using LocalBusinessDirectory.Application.Common.Validation;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using LocalBusinessDirectory.Application.Common;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Datos generales del sitio.</summary>
public sealed class AppOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "App";

    /// <summary>URL pública absoluta (p. ej. https://directorio.co) usada en correos y SEO.</summary>
    [NotEmptyOrWhitespace, Url]
    public string BaseUrl { get; set; } = "https://localhost:5001";

    /// <summary>Nombre del sitio.</summary>
    [NotEmptyOrWhitespace]
    public string SiteName { get; set; } = "Nayuba";
}

/// <summary>
/// Datos del responsable del tratamiento y del prestador del servicio que exigen la Ley 1581 de 2012 y la Ley 1480 de
/// 2011. Se muestran en los términos de uso y en la política de datos (sección <c>Legal</c> de appsettings).
/// </summary>
public sealed class LegalOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Legal";

    /// <summary>Nombre del responsable.</summary>
    public string ResponsibleName { get; set; } = string.Empty;

    /// <summary>"persona natural" o "persona jurídica".</summary>
    [NotEmptyOrWhitespace]
    public string ResponsibleType { get; set; } = "persona natural";

    /// <summary>Documento de identidad.</summary>
    public string DocumentId { get; set; } = string.Empty;

    /// <summary>Dirección.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>Ciudad.</summary>
    public string City { get; set; } = string.Empty;

    /// <summary>Correo electrónico.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Teléfono.</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Fecha de la última actualización de los documentos legales (aaaa-mm-dd).</summary>
    public string LastUpdated { get; set; } = "2026-11-28";

    /// <summary>Devuelve el valor o una marca de pendiente.</summary>
    /// <param name="value">Valor.</param>
    /// <param name="what">Dato pendiente.</param>
    /// <returns>El texto resultante.</returns>
    public static string OrPending(string? value, string what) => string.IsNullOrWhiteSpace(value) ? $"[pendiente: {what}]" : value;
}

/// <summary>Configuración de Google Maps.</summary>
public sealed class GoogleMapsOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "GoogleMaps";

    /// <summary>Clave de la API.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Identificador del mapa.</summary>
    [NotEmptyOrWhitespace]
    public string MapId { get; set; } = "DEMO_MAP_ID";

    /// <summary>Si está activo.</summary>
    public bool Enabled => !string.IsNullOrWhiteSpace(ApiKey);
}

/// <summary>Implementación de <see cref="IAppUrls"/>.</summary>
/// <param name="options">Opciones.</param>
public sealed class AppUrls(IOptions<AppOptions> options) : IAppUrls
{
    private readonly IOptions<AppOptions> _options = options ?? throw new ArgumentNullException(nameof(options));

    private string Base => _options.Value.BaseUrl.TrimEnd('/');

    /// <inheritdoc />
    public string Home() => Base + "/";

    /// <inheritdoc />
    public string VerifyEmail(string token) => $"{Base}/cuenta/verificar-correo?token={Uri.EscapeDataString(token)}";

    /// <inheritdoc />
    public string ResetPassword(string token) => $"{Base}/cuenta/restablecer?token={Uri.EscapeDataString(token)}";

    /// <inheritdoc />
    public string BusinessPage(string slug) => $"{Base}/negocios/{Uri.EscapeDataString(slug)}";

    /// <inheritdoc />
    public string ManageBusiness(Guid businessId) => $"{Base}/mis-negocios/{businessId}";

    /// <inheritdoc />
    public string Billing() => $"{Base}/mis-pagos";
}

/// <summary>Encabezados de seguridad y Content-Security-Policy con nonce por petición.</summary>
/// <param name="next">Siguiente elemento de la cadena.</param>
/// <param name="maps">Opciones <see cref="GoogleMapsOptions"/>.</param>
/// <param name="environment">Dependencia <see cref="IWebHostEnvironment"/>.</param>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IOptions<GoogleMapsOptions> maps, IWebHostEnvironment environment)
{
    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));
    private readonly IOptions<GoogleMapsOptions> _maps = maps ?? throw new ArgumentNullException(nameof(maps));

    // En desarrollo, Visual Studio inyecta BrowserLink y la recarga automática (_framework/aspnetcore-browser-refresh.js)
    // sin el nonce: sin 'strict-dynamic' basta 'self' para permitirlos, y conectan por WebSocket a localhost.
    private readonly bool isDevelopment = (environment ?? throw new ArgumentNullException(nameof(environment))).IsDevelopment();

    /// <summary>Clave del nonce en la petición.</summary>
    public const string NonceKey = "csp-nonce";

    /// <summary>Procesa la petición.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        // Las páginas de error (UseStatusCodePagesWithReExecute / UseExceptionHandler) vuelven a pasar por aquí con el
        // mismo HttpContext. Un nonce nuevo no llegaría a la cabecera (ya la fija el OnStarting de la primera pasada) y
        // la CSP bloquearía los scripts de la página de error: se conserva el de la primera pasada.
        if (context.Items.ContainsKey(NonceKey))
        {
            return _next(context);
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

            var google = _maps.Value.Enabled
                ? " https://*.googleapis.com https://*.gstatic.com https://*.google.com https://*.ggpht.com https://*.googleusercontent.com"
                : string.Empty;
            headers.ContentSecurityPolicy = string.Join("; ",
                "default-src 'self'",
                isDevelopment
                    ? $"script-src 'self' 'nonce-{nonce}' https:"
                    : $"script-src 'self' 'nonce-{nonce}' 'strict-dynamic' https:",
                $"style-src 'self' 'unsafe-inline'{(_maps.Value.Enabled ? " https://fonts.googleapis.com" : string.Empty)}",
                $"img-src 'self' data: blob:{google}",
                $"font-src 'self'{(_maps.Value.Enabled ? " https://fonts.gstatic.com" : string.Empty)}",
                $"connect-src 'self'{google}{(isDevelopment ? " http://localhost:* https://localhost:* ws://localhost:* wss://localhost:*" : string.Empty)}",
                $"frame-src 'self'{(_maps.Value.Enabled ? " https://*.google.com" : string.Empty)}",
                $"worker-src 'self' blob:",
                "object-src 'none'",
                "base-uri 'self'",
                "frame-ancestors 'none'",
                "form-action 'self' https://accounts.google.com https://login.microsoftonline.com https://login.live.com https://www.facebook.com");
            return Task.CompletedTask;
        });

        return _next(context);
    }
}

/// <summary>Acceso al nonce de la Content-Security-Policy.</summary>
public static class CspExtensions
{
    /// <summary>Nonce de la petición.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <returns>El texto resultante.</returns>
    public static string CspNonce(this HttpContext context) =>
        context.Items.TryGetValue(SecurityHeadersMiddleware.NonceKey, out var value) ? (string)value! : string.Empty;
}

/// <summary>Cookie esencial con un identificador aleatorio de visitante (solo se almacena su HMAC).</summary>
public static class VisitorId
{
    /// <summary>Nombre de la cookie.</summary>
    public const string CookieName = "__Host-lbd.vid";

    /// <summary>Obtiene o crea el identificador del visitante.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <returns>El texto resultante.</returns>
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

    /// <summary>Indica si el navegador parece un robot.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool IsBot(HttpContext context)
    {
        var agent = context.Request.Headers.UserAgent.ToString();
        return string.IsNullOrWhiteSpace(agent) || BotMarkers.Any(m => agent.Contains(m, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Claves de los avisos entre peticiones.</summary>
public static class FlashMessages
{
    /// <summary>Clave o indicador de éxito.</summary>
    public const string Success = "flash:success";

    /// <summary>Error.</summary>
    public const string Error = "flash:error";
}

/// <summary>Marcadores del sitio para los artículos del blog: <c>{{sitio.nombre}}</c> y <c>{{sitio.url}}</c>.</summary>
/// <param name="options">Opciones.</param>
public sealed class SiteBlogTokenProvider(IOptions<AppOptions> options) : LocalBusinessDirectory.Application.Content.IBlogTokenProvider
{
    private readonly IOptions<AppOptions> _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<string, string>> GetTokensAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["sitio.nombre"] = _options.Value.SiteName,
            ["sitio.url"] = _options.Value.BaseUrl.TrimEnd('/')
        });
}
