using System.Security.Claims;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Domain.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace LocalBusinessDirectory.Web.Infrastructure;

public static class AuthSchemes
{
    public const string Cookie = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string External = "External";
}

public static class AppClaims
{
    public const string SessionId = "lbd:sid";
    public const string SecurityStamp = "lbd:stamp";
    public const string EmailVerified = "lbd:email_verified";
}

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
}

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static Guid GetRequiredUserId(this ClaimsPrincipal user) =>
        user.GetUserId() ?? throw new InvalidOperationException("Usuario no autenticado.");

    public static Guid GetSessionId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(AppClaims.SessionId), out var id) ? id : Guid.Empty;

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(RoleNames.Admin);

    public static bool IsEmailVerified(this ClaimsPrincipal user) => user.FindFirstValue(AppClaims.EmailVerified) == "true";

    public static string DisplayName(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    public static string? Email(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Email);
}

public static class HttpContextExtensions
{
    public static RequestContext ToRequestContext(this HttpContext context) =>
        new(context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString());

    public static Actor ToActor(this HttpContext context) =>
        new(context.User.GetRequiredUserId(), context.User.IsAdmin(), context.Connection.RemoteIpAddress?.ToString());
}

/// <summary>Emite y valida la cookie de autenticación propia, vinculada a una sesión de servidor.</summary>
public static class AuthCookie
{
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
            ExpiresUtc = user.ExpiresAt,
            AllowRefresh = true,
            IssuedUtc = DateTimeOffset.UtcNow
        });
    }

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
