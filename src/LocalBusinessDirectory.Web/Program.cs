using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using System.Threading.RateLimiting;
using LocalBusinessDirectory.Application;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Infrastructure;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.Infrastructure.Services;
using LocalBusinessDirectory.Web.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

// Números y fechas de formularios en formato invariante (punto decimal); la presentación usa es-CO explícitamente.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("es-CO");

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
StartupConfiguration.Apply(builder);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(configuration);
builder.Services.AddOptions<AppOptions>().Bind(configuration.GetSection(AppOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddSingleton<LocalBusinessDirectory.Application.Content.IBlogTokenProvider, SiteBlogTokenProvider>();
builder.Services.AddOptions<LegalOptions>().Bind(configuration.GetSection(LegalOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<GoogleMapsOptions>().Bind(configuration.GetSection(GoogleMapsOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddSingleton<IAppUrls, AppUrls>();
builder.Services.AddSingleton<IScriptImportMap, ScriptImportMap>();
builder.Services.AddSingleton<ICssBundles, CssBundles>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserLocation, UserLocation>();
builder.Services.AddScoped<IUserFavorites, UserFavorites>();

// Razor codifica los caracteres especiales de HTML pero deja legibles las tildes y la ñ.
builder.Services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddDataProtection()
    .SetApplicationName("local-business-directory")
    .PersistKeysToDbContext<AppDbContext>();

// Autenticación propia con cookies (sin ASP.NET Core Identity).
var auth = builder.Services.AddAuthentication(AuthSchemes.Cookie)
    .AddCookie(AuthSchemes.Cookie, options =>
    {
        options.Cookie.Name = "__Host-lbd.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = "/";
        options.Cookie.IsEssential = true;
        options.SlidingExpiration = true;
        options.LoginPath = "/cuenta/ingresar";
        options.LogoutPath = "/cuenta/salir";
        options.AccessDeniedPath = "/cuenta/acceso-denegado";
        options.ReturnUrlParameter = "returnUrl";
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = AuthCookie.ValidatePrincipalAsync,
            OnRedirectToLogin = context =>
            {
                if (IsAjax(context.Request))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }
        };
    })
    .AddCookie(AuthSchemes.External, options =>
    {
        options.Cookie.Name = "__Host-lbd.ext";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
    });

builder.Services.AddOptions<CookieAuthenticationOptions>(AuthSchemes.Cookie)
    .Configure<IOptions<SecurityOptions>>((cookie, security) => cookie.ExpireTimeSpan = TimeSpan.FromHours(security.Value.SessionHours));

builder.Services.AddOptions<ExternalAuthenticationOptions>().Bind(configuration.GetSection(ExternalAuthenticationOptions.SectionName))
    .ValidateDataAnnotations().ValidateOnStart();
var external = configuration.GetSection(ExternalAuthenticationOptions.SectionName).Get<ExternalAuthenticationOptions>() ?? new ExternalAuthenticationOptions();
var externalProviders = new List<string>();
if (external.Google.ClientId is { Length: > 0 } googleId)
{
    auth.AddGoogle("Google", options =>
    {
        options.SignInScheme = AuthSchemes.External;
        options.ClientId = googleId;
        options.ClientSecret = external.Google.ClientSecret!;
        options.CallbackPath = "/signin-google";
        options.UsePkce = true;
        options.ClaimActions.MapJsonKey("email_verified", "email_verified");
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
    });
    externalProviders.Add("Google");
}

if (external.Microsoft.ClientId is { Length: > 0 } microsoftId)
{
    auth.AddMicrosoftAccount("Microsoft", options =>
    {
        options.SignInScheme = AuthSchemes.External;
        options.ClientId = microsoftId;
        options.ClientSecret = external.Microsoft.ClientSecret!;
        options.CallbackPath = "/signin-microsoft";
        options.UsePkce = true;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
    });
    externalProviders.Add("Microsoft");
}

if (external.Facebook.AppId is { Length: > 0 } facebookId)
{
    auth.AddFacebook("Facebook", options =>
    {
        options.SignInScheme = AuthSchemes.External;
        options.AppId = facebookId;
        options.AppSecret = external.Facebook.AppSecret!;
        options.CallbackPath = "/signin-facebook";
        options.UsePkce = true;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
    });
    externalProviders.Add("Facebook");
}

builder.Services.AddSingleton(new ExternalProviderRegistry(externalProviders));

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.AdminOnly, policy => policy.RequireAuthenticatedUser().RequireRole(RoleNames.Admin));

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-lbd.af";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.HeaderName = "RequestVerificationToken";
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<ConcurrencyConflictFilter>();
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimitPolicies.Auth, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = context.RequestServices.GetRequiredService<IOptions<SecurityOptions>>().Value.AuthRequestsPerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
    options.AddPolicy(RateLimitPolicies.Tracking, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy(RateLimitPolicies.Writes, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = context.RequestServices.GetRequiredService<IOptions<SecurityOptions>>().Value.WritesPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["image/svg+xml", "application/xml"]);
});

// Recarga en caliente: Tailwind regenera site.css en cuanto cambian las vistas o Styles/ (solo en desarrollo).
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHostedService<TailwindWatchService>();
}

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

var app = builder.Build();

await InitializeDatabaseAsync(app);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseHttpsRedirection();
// Diagnóstico: número y duración de las consultas SQL de cada petición en la cabecera Server-Timing
// (visible en las herramientas del navegador, pestaña Red → Tiempos).
app.Use(async (context, next) =>
{
    var metrics = LocalBusinessDirectory.Infrastructure.Persistence.QueryMetrics.Begin();
    context.Response.OnStarting(() =>
    {
        context.Response.Headers.Append("Server-Timing",
            $"db;desc=\"{metrics.Count} consultas SQL\";dur={metrics.ElapsedMs.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}");
        return Task.CompletedTask;
    });
    await next();
});

// En desarrollo no se comprime: Browser Link y la recarga en caliente de Visual Studio necesitan inyectar sus scripts en el HTML.
if (!app.Environment.IsDevelopment())
{
    app.UseResponseCompression();
}
app.UseMiddleware<SecurityHeadersMiddleware>();
// Hojas por vista agrupadas por <css-bundle> (un solo archivo por vista en producción, /bundles/{hash}.css).
app.UseMiddleware<CssBundleMiddleware>();

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.Context.Request.Query.ContainsKey("v"))
        {
            ctx.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        }
        else if (ctx.File.Name.EndsWith(".js", StringComparison.OrdinalIgnoreCase) || ctx.File.Name.EndsWith(".css", StringComparison.OrdinalIgnoreCase))
        {
            // Sin versión: el navegador revalida (ETag) en cada uso en lugar de reutilizar una copia vieja.
            ctx.Context.Response.Headers.CacheControl = "no-cache";
        }
    }
});

var storage = app.Services.GetRequiredService<ILocalFileStorage>();
Directory.CreateDirectory(storage.RootPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storage.RootPath),
    RequestPath = app.Services.GetRequiredService<IOptions<StorageOptions>>().Value.PublicBasePath,
    ServeUnknownFileTypes = false,
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.CacheControl = "public,max-age=2592000";
        ctx.Context.Response.Headers.XContentTypeOptions = "nosniff";
        ctx.Context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
    }
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllerRoute("areas", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllers();

await app.RunAsync();

static bool IsAjax(HttpRequest request) =>
    request.Headers.XRequestedWith == "fetch" || request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

static async Task InitializeDatabaseAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<AppDbContext>();
    var options = services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
    if (options.MigrateOnStartup)
    {
        await db.Database.MigrateAsync();
    }

    if (options.SeedOnStartup)
    {
        await services.GetRequiredService<IDatabaseSeeder>().SeedAsync();
        await services.GetRequiredService<IAdminBootstrapService>().ApplyAllAsync();
        if (options.SeedSamplePlaces)
        {
            await services.GetRequiredService<IDatabaseSeeder>().SeedSamplePlacesAsync();
        }
    }
}

/// <summary>Punto de entrada de la aplicación.</summary>
public partial class Program;
