using System.Security.Claims;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Web.Resources;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>Esquemas de autenticación de la aplicación.</summary>
public static class AuthSchemes
{
    /// <summary>Esquema de la cookie de sesión.</summary>
    public const string Cookie = CookieAuthenticationDefaults.AuthenticationScheme;

    /// <summary>Esquema temporal de los proveedores externos.</summary>
    public const string External = "External";
}

/// <summary>Nombres de los claims propios de la sesión.</summary>
public static class AppClaims
{
    /// <summary>Identificador de la sesión.</summary>
    public const string SessionId = "lbd:sid";

    /// <summary>Sello que invalida las sesiones al cambiar.</summary>
    public const string SecurityStamp = "lbd:stamp";

    /// <summary>Si el correo está verificado.</summary>
    public const string EmailVerified = "lbd:email_verified";
}

/// <summary>Nombres de las políticas de autorización.</summary>
public static class Policies
{
    /// <summary>Solo administradores.</summary>
    public const string AdminOnly = "AdminOnly";
}

/// <summary>Lectura de los datos del usuario autenticado.</summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>Identificador del usuario.</summary>
    /// <param name="user">Usuario.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    public static Guid? GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>Identificador del usuario; falla si no hay sesión.</summary>
    /// <param name="user">Usuario.</param>
    /// <returns>Los datos solicitados (<see cref="Guid"/>).</returns>
    public static Guid GetRequiredUserId(this ClaimsPrincipal user) =>
        user.GetUserId() ?? throw new InvalidOperationException(ErrorMessages.UsuarioNoAutenticado);

    /// <summary>Identificador de la sesión.</summary>
    /// <param name="user">Usuario.</param>
    /// <returns>Los datos solicitados (<see cref="Guid"/>).</returns>
    public static Guid GetSessionId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(AppClaims.SessionId), out var id) ? id : Guid.Empty;

    /// <summary>Indica si es administrador.</summary>
    /// <param name="user">Usuario.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(RoleNames.Admin);

    /// <summary>Indica si verificó su correo.</summary>
    /// <param name="user">Usuario.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public static bool IsEmailVerified(this ClaimsPrincipal user) => user.FindFirstValue(AppClaims.EmailVerified) == "true";

    /// <summary>Nombre para mostrar del usuario.</summary>
    /// <param name="user">Usuario.</param>
    /// <returns>El texto resultante.</returns>
    public static string DisplayName(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    /// <summary>Correo del usuario.</summary>
    /// <param name="user">Usuario.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    public static string? Email(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Email);
}

/// <summary>Datos de la petición actual para los servicios.</summary>
public static class HttpContextExtensions
{
    /// <summary>IP y navegador de la petición.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <returns>Los datos solicitados (<see cref="RequestContext"/>).</returns>
    public static RequestContext ToRequestContext(this HttpContext context) =>
        new(context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString());

    /// <summary>Usuario que ejecuta la operación.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <returns>Los datos solicitados (<see cref="Actor"/>).</returns>
    public static Actor ToActor(this HttpContext context) =>
        new(context.User.GetRequiredUserId(), context.User.IsAdmin(), context.Connection.RemoteIpAddress?.ToString());
}

/// <summary>Emite y valida la cookie de autenticación propia, vinculada a una sesión de servidor.</summary>
public static class AuthCookie
{
    /// <summary>Construye la identidad de la cookie.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="sessionId">Identificador de la sesión.</param>
    /// <param name="displayName">Nombre para mostrar.</param>
    /// <param name="email">Correo electrónico.</param>
    /// <param name="emailVerified">Si el proveedor verificó el correo.</param>
    /// <param name="roles">Roles.</param>
    /// <param name="stamp">Sello de seguridad.</param>
    /// <returns>Los datos solicitados (<see cref="ClaimsPrincipal"/>).</returns>
    public static ClaimsPrincipal BuildPrincipal(Guid userId, Guid sessionId, string displayName, string email, bool emailVerified, IEnumerable<string> roles, string stamp)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Email, email),
            new(AppClaims.SessionId, sessionId.ToString()),
            new(AppClaims.SecurityStamp, stamp),
            new(AppClaims.EmailVerified, emailVerified ? "true" : "false")
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, AuthSchemes.Cookie, ClaimTypes.Name, ClaimTypes.Role));
    }

    /// <summary>Inicia sesión: descarta cualquier cookie previa y emite una nueva para la sesión recién creada.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <param name="user">Usuario.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    public static async Task SignInAsync(HttpContext context, AuthenticatedUser user)
    {
        var previousSession = context.User.GetSessionId();
        if (previousSession != Guid.Empty)
        {
            var auth = context.RequestServices.GetRequiredService<IAuthService>();
            await auth.SignOutAsync(previousSession);
        }

        await context.SignOutAsync(AuthSchemes.External);
        var principal = BuildPrincipal(user.UserId, user.SessionId, user.DisplayName, user.Email, user.EmailVerified, user.Roles, user.SecurityStamp);
        await context.SignInAsync(AuthSchemes.Cookie, principal, new AuthenticationProperties
        {
            IsPersistent = user.IsPersistent,
            ExpiresUtc = new DateTimeOffset(user.ExpiresAt, TimeSpan.Zero),
            AllowRefresh = true,
            IssuedUtc = DateTimeOffset.UtcNow
        });
    }

    /// <summary>Comprueba que la sesión de la cookie siga vigente.</summary>
    /// <param name="context">Contexto de la petición.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var userId = principal?.GetUserId();
        var sessionId = principal?.GetSessionId() ?? Guid.Empty;
        var stamp = principal?.FindFirstValue(AppClaims.SecurityStamp);
        if (userId is null || sessionId == Guid.Empty || stamp is null)
        {
            await RejectAsync(context);
            return;
        }

        var auth = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();
        var current = await auth.ValidateSessionAsync(sessionId, userId.Value, stamp, context.HttpContext.RequestAborted);
        if (current is null)
        {
            await RejectAsync(context);
            return;
        }

        var currentRoles = principal!.FindAll(ClaimTypes.Role).Select(c => c.Value).OrderBy(r => r);
        var changed = principal.DisplayName() != current.DisplayName ||
                      principal.IsEmailVerified() != current.EmailVerified ||
                      !currentRoles.SequenceEqual(current.Roles.OrderBy(r => r));
        if (changed)
        {
            context.ReplacePrincipal(BuildPrincipal(current.UserId, current.SessionId, current.DisplayName, current.Email, current.EmailVerified, current.Roles, current.SecurityStamp));
            context.ShouldRenew = true;
        }
    }

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(AuthSchemes.Cookie);
    }
}
