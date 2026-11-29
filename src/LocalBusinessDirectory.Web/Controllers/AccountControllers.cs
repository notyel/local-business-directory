using System.Security.Claims;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Web.Infrastructure;
using LocalBusinessDirectory.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LocalBusinessDirectory.Web.Controllers;

[Route("cuenta")]
public sealed class AccountController(IAuthService auth, IAccountRecoveryService recovery, ExternalProviderRegistry providers) : AppController
{
    [HttpGet("registro")]
    public IActionResult Register(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        SetAuthViewData("Crear cuenta", returnUrl);
        return View(new RegisterInput());
    }

    [HttpPost("registro")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Register(RegisterInput input, string? returnUrl, CancellationToken cancellationToken)
    {
        SetAuthViewData("Crear cuenta", returnUrl);
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await auth.RegisterAsync(input, HttpContext.ToRequestContext(), cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }

        await AuthCookie.SignInAsync(HttpContext, result.Value!);
        Flash("¡Bienvenido! Te enviamos un correo para verificar tu cuenta.");
        return RedirectToLocal(returnUrl);
    }

    [HttpGet("ingresar")]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        SetAuthViewData("Ingresar", returnUrl);
        return View(new LoginInput());
    }

    [HttpPost("ingresar")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl, CancellationToken cancellationToken)
    {
        SetAuthViewData("Ingresar", returnUrl);
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await auth.PasswordSignInAsync(input, HttpContext.ToRequestContext(), cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result);
            input.Password = string.Empty;
            return View(input);
        }

        await AuthCookie.SignInAsync(HttpContext, result.Value!);
        return RedirectToLocal(returnUrl);
    }

    [HttpPost("salir")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var sessionId = User.GetSessionId();
        if (sessionId != Guid.Empty)
        {
            await auth.SignOutAsync(sessionId, cancellationToken);
        }

        await HttpContext.SignOutAsync(AuthSchemes.Cookie);
        await HttpContext.SignOutAsync(AuthSchemes.External);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("verificar-correo")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> VerifyEmail(string? token, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Verificación de correo";
        ViewData["Robots"] = "noindex";
        var result = await recovery.VerifyEmailAsync(token ?? string.Empty, cancellationToken);
        if (!result.Succeeded)
        {
            return View(false);
        }

        // Redirección (PRG): la sesión se actualiza al comienzo de cada petición, así que la página de éxito, ya en una
        // petición nueva, ve el correo verificado (sin el aviso «Verifica tu correo» de la cabecera). El token tampoco
        // queda en la URL de la página que el usuario comparte o recarga.
        TempData[EmailJustVerifiedKey] = true;
        return RedirectToAction(nameof(EmailVerified));
    }

    private const string EmailJustVerifiedKey = "email-verified";

    [HttpGet("correo-verificado")]
    public IActionResult EmailVerified()
    {
        if (TempData[EmailJustVerifiedKey] is not true)
        {
            return User.Identity?.IsAuthenticated == true ? Redirect("/perfil") : RedirectToAction(nameof(Login));
        }

        ViewData["Title"] = "Correo verificado";
        ViewData["Robots"] = "noindex";
        return View("VerifyEmail", true);
    }

    [HttpPost("reenviar-verificacion")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ResendVerification(CancellationToken cancellationToken)
    {
        var result = await recovery.ResendVerificationAsync(CurrentUserId, cancellationToken);
        if (result.Succeeded)
        {
            Flash("Te enviamos un nuevo correo de verificación. Revisa tu bandeja de entrada.");
        }
        else
        {
            FlashError(result.FirstError);
        }

        var referer = Request.Headers.Referer.ToString();
        return Uri.TryCreate(referer, UriKind.Absolute, out var uri) && uri.Host == Request.Host.Host
            ? LocalRedirect(uri.PathAndQuery)
            : RedirectToAction("Index", "Home");
    }

    [HttpGet("olvide-contrasena")]
    public IActionResult ForgotPassword()
    {
        ViewData["Title"] = "Recuperar contraseña";
        ViewData["Robots"] = "noindex";
        return View(new ForgotPasswordInput());
    }

    [HttpPost("olvide-contrasena")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordInput input, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Recuperar contraseña";
        ViewData["Robots"] = "noindex";
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        await recovery.RequestPasswordResetAsync(input.Email, cancellationToken);
        ViewData["Sent"] = true;
        return View(new ForgotPasswordInput());
    }

    [HttpGet("restablecer")]
    public async Task<IActionResult> ResetPassword(string? token, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Restablecer contraseña";
        ViewData["Robots"] = "noindex";
        var valid = await recovery.ValidateResetTokenAsync(token ?? string.Empty, cancellationToken);
        ViewData["InvalidToken"] = !valid.Succeeded;
        return View(new ResetPasswordInput { Token = token ?? string.Empty });
    }

    [HttpPost("restablecer")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ResetPassword(ResetPasswordInput input, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Restablecer contraseña";
        ViewData["Robots"] = "noindex";
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await recovery.ResetPasswordAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.FirstError == AccountRecoveryService.InvalidLinkMessage)
            {
                ViewData["InvalidToken"] = true;
            }

            AddErrors(result);
            return View(input);
        }

        await HttpContext.SignOutAsync(AuthSchemes.Cookie);
        Flash("Tu contraseña se actualizó. Ya puedes ingresar.");
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("acceso-denegado")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("~/Views/Error/Error.cshtml", 403);
    }

    private void SetAuthViewData(string title, string? returnUrl)
    {
        ViewData["Title"] = title;
        ViewData["Robots"] = "noindex";
        ViewData["ReturnUrl"] = returnUrl is not null && Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        ViewData["Providers"] = providers.Providers;
    }
}

public sealed class ForgotPasswordInput
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Ingresa tu correo.")]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Correo inválido.")]
    [System.ComponentModel.DataAnnotations.Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;
}

[Route("cuenta/externo")]
public sealed class ExternalAuthController(IExternalAuthService externalAuth, ExternalProviderRegistry providers) : AppController
{
    private const string LinkModeKey = "link-user";

    [HttpPost("{provider}")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public IActionResult Challenge(string provider, string? returnUrl, bool rememberMe = true)
    {
        if (!providers.IsEnabled(provider))
        {
            return NotFound();
        }

        var redirect = Url.Action(nameof(Callback), new { returnUrl = returnUrl is not null && Url.IsLocalUrl(returnUrl) ? returnUrl : null })!;
        var properties = new AuthenticationProperties { RedirectUri = redirect };
        properties.Items["remember"] = rememberMe ? "1" : "0";
        return Challenge(properties, provider);
    }

    [HttpPost("vincular/{provider}")]
    [Authorize]
    public IActionResult Link(string provider)
    {
        if (!providers.IsEnabled(provider))
        {
            return NotFound();
        }

        var properties = new AuthenticationProperties { RedirectUri = Url.Action(nameof(LinkCallback)) };
        properties.Items[LinkModeKey] = CurrentUserId.ToString();
        return Challenge(properties, provider);
    }

    [HttpGet("retorno")]
    public async Task<IActionResult> Callback(string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await HttpContext.AuthenticateAsync(AuthSchemes.External);
        if (!result.Succeeded || result.Principal is null)
        {
            FlashError("No se pudo completar el inicio de sesión con el proveedor externo.");
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        var identity = ToIdentity(result);
        await HttpContext.SignOutAsync(AuthSchemes.External);
        if (identity is null)
        {
            FlashError("El proveedor no devolvió una identidad válida.");
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        var persistent = result.Properties?.Items.TryGetValue("remember", out var remember) == true && remember == "1";
        var signIn = await externalAuth.SignInAsync(identity, persistent, HttpContext.ToRequestContext(), cancellationToken);
        if (!signIn.Succeeded)
        {
            FlashError(signIn.FirstError);
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        switch (signIn.Value!.Status)
        {
            case ExternalSignInStatus.SignedIn:
                await AuthCookie.SignInAsync(HttpContext, signIn.Value.User!);
                if (signIn.Value.IsNewUser)
                {
                    Flash($"¡Bienvenido! Tu cuenta se creó con {identity.Provider}.");
                }

                return RedirectToLocal(returnUrl);
            case ExternalSignInStatus.Blocked:
                FlashError(AuthService.BlockedMessage);
                return RedirectToAction("Login", "Account");
            default:
                FlashError($"Ya existe una cuenta con el correo {signIn.Value.Email}. Ingresa con tu contraseña y vincula {identity.Provider} desde tu perfil.");
                return RedirectToAction("Login", "Account", new { returnUrl });
        }
    }

    [HttpGet("vincular-retorno")]
    [Authorize]
    public async Task<IActionResult> LinkCallback(CancellationToken cancellationToken)
    {
        var result = await HttpContext.AuthenticateAsync(AuthSchemes.External);
        await HttpContext.SignOutAsync(AuthSchemes.External);
        if (!result.Succeeded || result.Properties?.Items.TryGetValue(LinkModeKey, out var linkUser) != true || linkUser != CurrentUserId.ToString())
        {
            FlashError("No se pudo vincular la cuenta externa.");
            return RedirectToAction("Security", "Profile");
        }

        var identity = ToIdentity(result);
        var link = identity is null ? Result.Invalid("Identidad inválida.") : await externalAuth.LinkAsync(CurrentUserId, identity, cancellationToken);
        if (link.Succeeded)
        {
            Flash($"{identity!.Provider} quedó vinculado a tu cuenta.");
        }
        else
        {
            FlashError(link.FirstError);
        }

        return RedirectToAction("Security", "Profile");
    }

    private static ExternalIdentity? ToIdentity(AuthenticateResult result)
    {
        var principal = result.Principal!;
        var keyClaim = principal.FindFirst(ClaimTypes.NameIdentifier);
        // Los manejadores OAuth emiten los claims con el nombre del esquema como emisor.
        var provider = keyClaim?.Issuer ?? principal.Identity?.AuthenticationType;
        var key = keyClaim?.Value;
        if (string.IsNullOrWhiteSpace(provider) || string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        // Solo Google declara explícitamente la verificación del correo; los demás proveedores no se consideran verificados.
        var emailVerified = provider == "Google" &&
                            string.Equals(principal.FindFirstValue("email_verified"), "true", StringComparison.OrdinalIgnoreCase);
        return new ExternalIdentity(provider, key, principal.FindFirstValue(ClaimTypes.Email), emailVerified, principal.FindFirstValue(ClaimTypes.Name));
    }
}

[Authorize]
[Route("perfil")]
public sealed class ProfileController(IProfileService profiles, IExternalAuthService externalAuth, ExternalProviderRegistry providers) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var profile = await profiles.GetAsync(CurrentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Mi perfil";
        ViewData["Robots"] = "noindex";
        return View(profile);
    }

    [HttpPost("")]
    public async Task<IActionResult> UpdateName(string displayName, CancellationToken cancellationToken)
    {
        var result = await profiles.UpdateDisplayNameAsync(CurrentUserId, displayName, cancellationToken);
        if (result.Succeeded)
        {
            Flash("Tu nombre se actualizó.");
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("seguridad")]
    public async Task<IActionResult> Security(CancellationToken cancellationToken) => View(await BuildSecurityAsync(new ChangePasswordInput(), cancellationToken));

    [HttpPost("seguridad/contrasena")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "ChangePassword")] ChangePasswordInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await profiles.ChangePasswordAsync(CurrentUserId, User.GetSessionId(), input, cancellationToken);
            if (result.Succeeded)
            {
                Flash("Tu contraseña se actualizó y se cerraron tus otras sesiones.");
                return RedirectToAction(nameof(Security));
            }

            AddErrors(result, "ChangePassword");
        }

        return View(nameof(Security), await BuildSecurityAsync(new ChangePasswordInput(), cancellationToken));
    }

    [HttpPost("seguridad/sesiones/{id:guid}/cerrar")]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken cancellationToken)
    {
        var result = await profiles.RevokeSessionAsync(CurrentUserId, id, cancellationToken);
        if (id == User.GetSessionId() && result.Succeeded)
        {
            await HttpContext.SignOutAsync(AuthSchemes.Cookie);
            return RedirectToAction("Login", "Account");
        }

        if (result.Succeeded)
        {
            Flash("La sesión se cerró.");
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Security));
    }

    [HttpPost("seguridad/sesiones/cerrar-otras")]
    public async Task<IActionResult> RevokeOtherSessions(CancellationToken cancellationToken)
    {
        var count = await profiles.RevokeOtherSessionsAsync(CurrentUserId, User.GetSessionId(), cancellationToken);
        Flash(count == 0 ? "No había otras sesiones abiertas." : $"Se cerraron {count} sesión(es).");
        return RedirectToAction(nameof(Security));
    }

    [HttpPost("seguridad/proveedores/{provider}/desvincular")]
    public async Task<IActionResult> Unlink(string provider, CancellationToken cancellationToken)
    {
        var result = await externalAuth.UnlinkAsync(CurrentUserId, provider, cancellationToken);
        if (result.Succeeded)
        {
            Flash($"{provider} se desvinculó de tu cuenta.");
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Security));
    }

    [HttpGet("eliminar")]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Eliminar cuenta";
        ViewData["Robots"] = "noindex";
        return View(await profiles.GetAsync(CurrentUserId, cancellationToken));
    }

    [HttpPost("eliminar")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Delete(string? password, string? confirmation, CancellationToken cancellationToken)
    {
        var result = await profiles.DeleteAccountAsync(CurrentUserId, password, confirmation, cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result);
            ViewData["Title"] = "Eliminar cuenta";
            return View(await profiles.GetAsync(CurrentUserId, cancellationToken));
        }

        await HttpContext.SignOutAsync(AuthSchemes.Cookie);
        Flash("Tu cuenta y tus datos personales fueron eliminados.");
        return RedirectToAction("Index", "Home");
    }

    private async Task<SecurityViewModel> BuildSecurityAsync(ChangePasswordInput input, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Seguridad de la cuenta";
        ViewData["Robots"] = "noindex";
        var profile = await profiles.GetAsync(CurrentUserId, cancellationToken) ?? throw new InvalidOperationException();
        return new SecurityViewModel
        {
            Profile = profile,
            Sessions = await profiles.ListSessionsAsync(CurrentUserId, User.GetSessionId(), cancellationToken),
            AvailableProviders = providers.Providers.Where(p => !profile.LinkedProviders.Contains(p)).ToList(),
            ChangePassword = input
        };
    }
}
