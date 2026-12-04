using System.Security.Claims;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Web.Infrastructure;
using LocalBusinessDirectory.Web.Models;
using LocalBusinessDirectory.Web.Resources;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LocalBusinessDirectory.Web.Controllers;

/// <summary>Registro, inicio de sesión, verificación de correo y recuperación de contraseña.</summary>
/// <param name="auth">Dependencia <see cref="IAuthService"/>.</param>
/// <param name="recovery">Dependencia <see cref="IAccountRecoveryService"/>.</param>
/// <param name="providers">Proveedores.</param>
[Route("cuenta")]
public sealed class AccountController(IAuthService auth, IAccountRecoveryService recovery, ExternalProviderRegistry providers) : AppController
{
    private readonly IAuthService _auth = auth ?? throw new ArgumentNullException(nameof(auth));
    private readonly IAccountRecoveryService _recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
    private readonly ExternalProviderRegistry _providers = providers ?? throw new ArgumentNullException(nameof(providers));

    /// <summary>Registra una cuenta.</summary>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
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

    /// <summary>Registra una cuenta.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("registro")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Register(RegisterInput input, string? returnUrl, CancellationToken cancellationToken)
    {
        SetAuthViewData("Crear cuenta", returnUrl);
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await _auth.RegisterAsync(input, HttpContext.ToRequestContext(), cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }

        await AuthCookie.SignInAsync(HttpContext, result.Value!);
        Flash(UserMessages.BienvenidoTeEnviamosUnCorreoParaVerificarTu);
        return RedirectToLocal(returnUrl);
    }

    /// <summary>Inicia sesión.</summary>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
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

    /// <summary>Inicia sesión.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("ingresar")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl, CancellationToken cancellationToken)
    {
        SetAuthViewData("Ingresar", returnUrl);
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await _auth.PasswordSignInAsync(input, HttpContext.ToRequestContext(), cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result);
            input.Password = string.Empty;
            return View(input);
        }

        await AuthCookie.SignInAsync(HttpContext, result.Value!);
        return RedirectToLocal(returnUrl);
    }

    /// <summary>Cierra la sesión.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("salir")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var sessionId = User.GetSessionId();
        if (sessionId != Guid.Empty)
        {
            await _auth.SignOutAsync(sessionId, cancellationToken);
        }

        await HttpContext.SignOutAsync(AuthSchemes.Cookie);
        await HttpContext.SignOutAsync(AuthSchemes.External);
        return RedirectToAction("Index", "Home");
    }

    /// <summary>Verifica el correo con el enlace recibido.</summary>
    /// <param name="token">Token.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("verificar-correo")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> VerifyEmail(string? token, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Verificación de correo";
        ViewData["Robots"] = "noindex";
        var result = await _recovery.VerifyEmailAsync(token ?? string.Empty, cancellationToken);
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

    /// <summary>Muestra la confirmación de correo verificado.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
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

    /// <summary>Reenvía el correo de verificación.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("reenviar-verificacion")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ResendVerification(CancellationToken cancellationToken)
    {
        var result = await _recovery.ResendVerificationAsync(CurrentUserId, cancellationToken);
        if (result.Succeeded)
        {
            Flash(UserMessages.TeEnviamosUnNuevoCorreoDeVerificacionRevisa);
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

    /// <summary>Solicita la recuperación de contraseña.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("olvide-contrasena")]
    public IActionResult ForgotPassword()
    {
        ViewData["Title"] = "Recuperar contraseña";
        ViewData["Robots"] = "noindex";
        return View(new ForgotPasswordInput());
    }

    /// <summary>Solicita la recuperación de contraseña.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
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

        await _recovery.RequestPasswordResetAsync(input.Email, cancellationToken);
        ViewData["Sent"] = true;
        return View(new ForgotPasswordInput());
    }

    /// <summary>Restablece la contraseña.</summary>
    /// <param name="token">Token.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("restablecer")]
    public async Task<IActionResult> ResetPassword(string? token, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Restablecer contraseña";
        ViewData["Robots"] = "noindex";
        var valid = await _recovery.ValidateResetTokenAsync(token ?? string.Empty, cancellationToken);
        ViewData["InvalidToken"] = !valid.Succeeded;
        return View(new ResetPasswordInput { Token = token ?? string.Empty });
    }

    /// <summary>Restablece la contraseña.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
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

        var result = await _recovery.ResetPasswordAsync(input, cancellationToken);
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
        Flash(UserMessages.TuContrasenaSeActualizoYaPuedesIngresar);
        return RedirectToAction(nameof(Login));
    }

    /// <summary>Muestra el acceso denegado.</summary>
    /// <returns>Respuesta HTTP de la acción.</returns>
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
        ViewData["Providers"] = _providers.Providers;
    }
}

/// <summary>Datos para pedir la recuperación de contraseña.</summary>
public sealed class ForgotPasswordInput
{
    /// <summary>Correo electrónico.</summary>
    [System.ComponentModel.DataAnnotations.Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaTuCorreo))]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.CorreoInvalido))]
    [System.ComponentModel.DataAnnotations.Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;
}

/// <summary>Inicio de sesión con proveedores externos.</summary>
/// <param name="externalAuth">Dependencia <see cref="IExternalAuthService"/>.</param>
/// <param name="providers">Proveedores.</param>
[Route("cuenta/externo")]
public sealed class ExternalAuthController(IExternalAuthService externalAuth, ExternalProviderRegistry providers) : AppController
{
    private readonly IExternalAuthService _externalAuth = externalAuth ?? throw new ArgumentNullException(nameof(externalAuth));
    private readonly ExternalProviderRegistry _providers = providers ?? throw new ArgumentNullException(nameof(providers));

    private const string LinkModeKey = "link-user";

    /// <summary>Redirige al proveedor externo.</summary>
    /// <param name="provider">Proveedor externo.</param>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="rememberMe">Si se mantiene la sesión.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("{provider}")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public IActionResult Challenge(string provider, string? returnUrl, bool rememberMe = true)
    {
        if (!_providers.IsEnabled(provider))
        {
            return NotFound();
        }

        var redirect = Url.Action(nameof(Callback), new { returnUrl = returnUrl is not null && Url.IsLocalUrl(returnUrl) ? returnUrl : null })!;
        var properties = new AuthenticationProperties { RedirectUri = redirect };
        properties.Items["remember"] = rememberMe ? "1" : "0";
        return Challenge(properties, provider);
    }

    /// <summary>Inicia la vinculación de una cuenta externa.</summary>
    /// <param name="provider">Proveedor externo.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("vincular/{provider}")]
    [Authorize]
    public IActionResult Link(string provider)
    {
        if (!_providers.IsEnabled(provider))
        {
            return NotFound();
        }

        var properties = new AuthenticationProperties { RedirectUri = Url.Action(nameof(LinkCallback)) };
        properties.Items[LinkModeKey] = CurrentUserId.ToString();
        return Challenge(properties, provider);
    }

    /// <summary>Completa el inicio de sesión externo.</summary>
    /// <param name="returnUrl">Dirección a la que se vuelve.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("retorno")]
    public async Task<IActionResult> Callback(string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await HttpContext.AuthenticateAsync(AuthSchemes.External);
        if (!result.Succeeded || result.Principal is null)
        {
            FlashError(ErrorMessages.NoSePudoCompletarElInicioDeSesion);
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        var identity = ToIdentity(result);
        await HttpContext.SignOutAsync(AuthSchemes.External);
        if (identity is null)
        {
            FlashError(ErrorMessages.ElProveedorNoDevolvioUnaIdentidadValida);
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        var persistent = result.Properties?.Items.TryGetValue("remember", out var remember) == true && remember == "1";
        var signIn = await _externalAuth.SignInAsync(identity, persistent, HttpContext.ToRequestContext(), cancellationToken);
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
                    Flash(UserMessages.Format(UserMessages.BienvenidoTuCuentaSeCreoCon, identity.Provider));
                }

                return RedirectToLocal(returnUrl);
            case ExternalSignInStatus.Blocked:
                FlashError(AuthService.BlockedMessage);
                return RedirectToAction("Login", "Account");
            default:
                FlashError(ErrorMessages.Format(ErrorMessages.YaExisteUnaCuentaConElCorreoIngresa, signIn.Value.Email, identity.Provider));
                return RedirectToAction("Login", "Account", new { returnUrl });
        }
    }

    /// <summary>Completa la vinculación.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("vincular-retorno")]
    [Authorize]
    public async Task<IActionResult> LinkCallback(CancellationToken cancellationToken)
    {
        var result = await HttpContext.AuthenticateAsync(AuthSchemes.External);
        await HttpContext.SignOutAsync(AuthSchemes.External);
        if (!result.Succeeded || result.Properties?.Items.TryGetValue(LinkModeKey, out var linkUser) != true || linkUser != CurrentUserId.ToString())
        {
            FlashError(ErrorMessages.NoSePudoVincularLaCuentaExterna);
            return RedirectToAction("Security", "Profile");
        }

        var identity = ToIdentity(result);
        var link = identity is null ? Result.Invalid(ErrorMessages.IdentidadInvalida) : await _externalAuth.LinkAsync(CurrentUserId, identity, cancellationToken);
        if (link.Succeeded)
        {
            Flash(UserMessages.Format(UserMessages.QuedoVinculadoATuCuenta, identity!.Provider));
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

/// <summary>Perfil y seguridad de la cuenta.</summary>
/// <param name="profiles">Dependencia <see cref="IProfileService"/>.</param>
/// <param name="externalAuth">Dependencia <see cref="IExternalAuthService"/>.</param>
/// <param name="providers">Proveedores.</param>
[Authorize]
[Route("perfil")]
public sealed class ProfileController(IProfileService profiles, IExternalAuthService externalAuth, ExternalProviderRegistry providers) : AppController
{
    private readonly IProfileService _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
    private readonly IExternalAuthService _externalAuth = externalAuth ?? throw new ArgumentNullException(nameof(externalAuth));
    private readonly ExternalProviderRegistry _providers = providers ?? throw new ArgumentNullException(nameof(providers));

    /// <summary>Muestra el perfil.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var profile = await _profiles.GetAsync(CurrentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Mi perfil";
        ViewData["Robots"] = "noindex";
        return View(profile);
    }

    /// <summary>Cambia el nombre.</summary>
    /// <param name="displayName">Nombre para mostrar.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("")]
    public async Task<IActionResult> UpdateName(string displayName, CancellationToken cancellationToken)
    {
        var result = await _profiles.UpdateDisplayNameAsync(CurrentUserId, displayName, cancellationToken);
        if (result.Succeeded)
        {
            Flash(UserMessages.TuNombreSeActualizo);
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Muestra la seguridad de la cuenta.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("seguridad")]
    public async Task<IActionResult> Security(CancellationToken cancellationToken) => View(await BuildSecurityAsync(new ChangePasswordInput(), cancellationToken));

    /// <summary>Cambia la contraseña.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("seguridad/contrasena")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "ChangePassword")] ChangePasswordInput input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await _profiles.ChangePasswordAsync(CurrentUserId, User.GetSessionId(), input, cancellationToken);
            if (result.Succeeded)
            {
                Flash(UserMessages.TuContrasenaSeActualizoYSeCerraronTus);
                return RedirectToAction(nameof(Security));
            }

            AddErrors(result, "ChangePassword");
        }

        return View(nameof(Security), await BuildSecurityAsync(new ChangePasswordInput(), cancellationToken));
    }

    /// <summary>Cierra una sesión.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("seguridad/sesiones/{id:guid}/cerrar")]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken cancellationToken)
    {
        var result = await _profiles.RevokeSessionAsync(CurrentUserId, id, cancellationToken);
        if (id == User.GetSessionId() && result.Succeeded)
        {
            await HttpContext.SignOutAsync(AuthSchemes.Cookie);
            return RedirectToAction("Login", "Account");
        }

        if (result.Succeeded)
        {
            Flash(UserMessages.LaSesionSeCerro);
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Security));
    }

    /// <summary>Cierra las demás sesiones.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("seguridad/sesiones/cerrar-otras")]
    public async Task<IActionResult> RevokeOtherSessions(CancellationToken cancellationToken)
    {
        var count = await _profiles.RevokeOtherSessionsAsync(CurrentUserId, User.GetSessionId(), cancellationToken);
        Flash(count == 0 ? UserMessages.NoHabiaOtrasSesionesAbiertas : UserMessages.Format(UserMessages.SeCerraronSesionEs, count));
        return RedirectToAction(nameof(Security));
    }

    /// <summary>Desvincula un proveedor externo.</summary>
    /// <param name="provider">Proveedor externo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("seguridad/proveedores/{provider}/desvincular")]
    public async Task<IActionResult> Unlink(string provider, CancellationToken cancellationToken)
    {
        var result = await _externalAuth.UnlinkAsync(CurrentUserId, provider, cancellationToken);
        if (result.Succeeded)
        {
            Flash(UserMessages.Format(UserMessages.SeDesvinculoDeTuCuenta, provider));
        }
        else
        {
            FlashError(result.FirstError);
        }

        return RedirectToAction(nameof(Security));
    }

    /// <summary>Elimina la cuenta.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpGet("eliminar")]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Eliminar cuenta";
        ViewData["Robots"] = "noindex";
        return View(await _profiles.GetAsync(CurrentUserId, cancellationToken));
    }

    /// <summary>Elimina la cuenta.</summary>
    /// <param name="password">Contraseña.</param>
    /// <param name="confirmation">Frase de confirmación.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Respuesta HTTP de la acción.</returns>
    [HttpPost("eliminar")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Delete(string? password, string? confirmation, CancellationToken cancellationToken)
    {
        var result = await _profiles.DeleteAccountAsync(CurrentUserId, password, confirmation, cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result);
            ViewData["Title"] = "Eliminar cuenta";
            return View(await _profiles.GetAsync(CurrentUserId, cancellationToken));
        }

        await HttpContext.SignOutAsync(AuthSchemes.Cookie);
        Flash(UserMessages.TuCuentaYTusDatosPersonalesFueronEliminados);
        return RedirectToAction("Index", "Home");
    }

    private async Task<SecurityViewModel> BuildSecurityAsync(ChangePasswordInput input, CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Seguridad de la cuenta";
        ViewData["Robots"] = "noindex";
        var profile = await _profiles.GetAsync(CurrentUserId, cancellationToken) ?? throw new InvalidOperationException(ErrorMessages.NoExisteElPerfilDelUsuario);
        return new SecurityViewModel
        {
            Profile = profile,
            Sessions = await _profiles.ListSessionsAsync(CurrentUserId, User.GetSessionId(), cancellationToken),
            AvailableProviders = _providers.Providers.Where(p => !profile.LinkedProviders.Contains(p)).ToList(),
            ChangePassword = input
        };
    }
}
