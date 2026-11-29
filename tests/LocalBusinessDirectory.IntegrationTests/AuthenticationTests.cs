using System.Net;
using System.Text.RegularExpressions;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>US-003 y US-004: registro, ingreso, sesiones, bloqueo, verificación y recuperación.</summary>
[Collection(AppCollection.Name)]
public sealed class AuthenticationTests(TestApp app)
{
    private static Dictionary<string, string> RegisterForm(string email, string password = TestApp.DefaultPassword) => new()
    {
        ["DisplayName"] = "Ana Pérez",
        ["Email"] = email,
        ["Password"] = password,
        ["ConfirmPassword"] = password,
        ["AcceptTerms"] = "true"
    };

    [Fact]
    public async Task Register_creates_user_with_hashed_password_session_and_secure_cookie()
    {
        var client = app.CreateBrowser();
        var email = Samples.Email("reg");
        var response = await Html.PostFormAsync(client, "/cuenta/registro", "/cuenta/registro", RegisterForm(email));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-lbd.auth=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);

        var user = await app.WithDbAsync(db => db.Users.Include(u => u.Password).Include(u => u.Sessions).SingleAsync(u => u.NormalizedEmail == User.NormalizeEmail(email)));
        Assert.NotNull(user.Password);
        Assert.DoesNotContain(TestApp.DefaultPassword, user.Password!.PasswordHash);
        Assert.Equal(1, Convert.FromBase64String(user.Password.PasswordHash)[0]); // Formato v3 de PasswordHasher (PBKDF2)
        Assert.Single(user.Sessions);
        Assert.Null(user.EmailVerifiedAt);

        var verification = await app.WithDbAsync(db => db.EmailMessages.SingleAsync(m => m.ToAddress == email));
        Assert.Contains("/cuenta/verificar-correo?token=", verification.TextBody);

        var page = await client.GetStringAsync("/perfil");
        Assert.Contains(email, page);
    }

    [Fact]
    public async Task Register_with_existing_email_shows_error_and_does_not_duplicate()
    {
        var email = Samples.Email("dup");
        await app.CreateUserAsync(email);
        var response = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/registro", "/cuenta/registro", RegisterForm(email.ToUpperInvariant()));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Ya existe una cuenta con este correo", await response.Content.ReadAsStringAsync());
        Assert.Equal(1, await app.WithDbAsync(db => db.Users.CountAsync(u => u.NormalizedEmail == User.NormalizeEmail(email))));
    }

    [Theory]
    [InlineData("corta")]
    [InlineData("1234567890")]
    public async Task Register_rejects_weak_passwords(string password)
    {
        var response = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/registro", "/cuenta/registro", RegisterForm(Samples.Email("weak"), password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("contraseña", (await response.Content.ReadAsStringAsync()).ToLowerInvariant());
    }

    [Fact]
    public async Task Login_with_wrong_password_shows_generic_message_and_unknown_email_too()
    {
        var email = Samples.Email("login");
        await app.CreateUserAsync(email);
        foreach (var target in new[] { email, Samples.Email("nobody") })
        {
            var response = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/ingresar", "/cuenta/ingresar", new Dictionary<string, string>
            {
                ["Email"] = target,
                ["Password"] = "Contraseña-Incorrecta-1"
            });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(AuthService.InvalidCredentialsMessage, await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task Five_failed_attempts_lock_the_account_even_for_the_right_password()
    {
        var email = Samples.Email("lock");
        await app.CreateUserAsync(email);
        var client = app.CreateBrowser();
        for (var i = 0; i < 5; i++)
        {
            await Html.PostFormAsync(client, "/cuenta/ingresar", "/cuenta/ingresar", new Dictionary<string, string> { ["Email"] = email, ["Password"] = "Equivocada-123" });
        }

        var response = await Html.PostFormAsync(client, "/cuenta/ingresar", "/cuenta/ingresar", new Dictionary<string, string> { ["Email"] = email, ["Password"] = TestApp.DefaultPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Demasiados intentos fallidos", await response.Content.ReadAsStringAsync());
        var user = await app.WithDbAsync(db => db.Users.SingleAsync(u => u.NormalizedEmail == User.NormalizeEmail(email)));
        Assert.True(user.LockoutEnd > DateTime.UtcNow.AddMinutes(14));
        Assert.True(await app.WithDbAsync(db => db.LoginAttempts.CountAsync(a => a.NormalizedEmail == User.NormalizeEmail(email) && !a.Succeeded)) >= 6);
    }

    [Fact]
    public async Task Logout_revokes_server_session_so_old_cookie_no_longer_authenticates()
    {
        var email = Samples.Email("logout");
        await app.CreateUserAsync(email);
        var client = app.CreateBrowser();
        await Html.LoginAsync(client, email);

        // Copia de la cookie antes de salir (simula un robo de cookie).
        var stolen = app.CreateBrowser();
        var authCookie = await GetAuthCookieAsync(client);
        stolen.DefaultRequestHeaders.Add("Cookie", authCookie);
        Assert.Equal(HttpStatusCode.OK, (await stolen.GetAsync("/perfil")).StatusCode);

        var logout = await Html.PostFormAsync(client, "/perfil", "/cuenta/salir", new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);

        var afterLogout = await stolen.GetAsync("/perfil");
        Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
        Assert.StartsWith("/cuenta/ingresar", afterLogout.Headers.Location!.OriginalString.Replace("https://localhost", string.Empty));
        Assert.True(await app.WithDbAsync(db => db.UserSessions.AnyAsync(s => s.User.Email == email && s.RevokedReason == "SignOut")));
    }

    [Fact]
    public async Task Login_creates_a_new_session_identifier_each_time()
    {
        var email = Samples.Email("fixation");
        await app.CreateUserAsync(email);
        var client = app.CreateBrowser();
        await Html.LoginAsync(client, email);
        var first = await GetAuthCookieAsync(client);
        // Un segundo ingreso desde el mismo navegador (ya autenticado) debe emitir una sesión nueva.
        var relogin = await Html.PostFormAsync(client, "/perfil", "/cuenta/ingresar", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = TestApp.DefaultPassword
        });
        Assert.Equal(HttpStatusCode.Redirect, relogin.StatusCode);
        var second = await GetAuthCookieAsync(client);
        Assert.NotEqual(first, second);
        var sessions = await app.WithDbAsync(db => db.UserSessions.Where(s => s.User.Email == email).OrderBy(s => s.CreatedAt).ToListAsync());
        Assert.True(sessions.Count >= 3);
        Assert.Equal("SignOut", sessions[^2].RevokedReason);
    }

    [Fact]
    public async Task Post_without_antiforgery_token_is_rejected()
    {
        var response = await app.CreateBrowser().PostAsync("/cuenta/ingresar", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "x@y.test",
            ["Password"] = "algo"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task External_return_url_is_ignored_after_login()
    {
        var email = Samples.Email("redirect");
        await app.CreateUserAsync(email);
        var response = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/ingresar", "/cuenta/ingresar?returnUrl=https%3A%2F%2Fevil.example%2F", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = TestApp.DefaultPassword
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.DoesNotContain("evil.example", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Blocked_user_cannot_login()
    {
        var email = Samples.Email("blocked");
        var userId = await app.CreateUserAsync(email);
        await app.WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.Id == userId);
            user.Status = UserStatus.Blocked;
            await db.SaveChangesAsync();
        });
        var response = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/ingresar", "/cuenta/ingresar", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = TestApp.DefaultPassword
        });
        Assert.Contains("Tu cuenta está suspendida", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Email_verification_link_marks_email_verified_and_cannot_be_reused()
    {
        var client = app.CreateBrowser();
        var email = Samples.Email("verify");
        await Html.PostFormAsync(client, "/cuenta/registro", "/cuenta/registro", RegisterForm(email));
        var link = await LinkFromOutboxAsync(email, "verificar-correo");

        // El enlace verifica y redirige a la página de éxito, que ya ve la sesión actualizada (sin el aviso de la cabecera).
        var verify = await client.GetAsync(link);
        Assert.Equal(HttpStatusCode.Redirect, verify.StatusCode);
        Assert.Equal("/cuenta/correo-verificado", verify.Headers.Location?.OriginalString);
        var ok = await client.GetStringAsync("/cuenta/correo-verificado");
        Assert.Contains("Tu correo está confirmado", ok);
        Assert.Contains(email, ok);
        Assert.DoesNotContain("Verifica tu correo para registrar negocios", ok);
        Assert.DoesNotContain("Tu correo está confirmado", await client.GetStringAsync("/perfil")); // la página de éxito no se repite
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/cuenta/correo-verificado")).StatusCode);
        Assert.NotNull(await app.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.EmailVerifiedAt).SingleAsync()));

        var reused = await client.GetStringAsync(link);
        Assert.Contains("Este enlace ya venció o ya se usó", reused);
        var tampered = await client.GetStringAsync(link + "x");
        Assert.Contains("Este enlace ya venció o ya se usó", tampered);

        var token = Uri.UnescapeDataString(link.Split("token=")[1]);
        Assert.False(await app.WithDbAsync(db => db.UserTokens.AnyAsync(t => t.TokenHash == token)));
    }

    [Fact]
    public async Task Expired_verification_token_is_rejected()
    {
        var client = app.CreateBrowser();
        var email = Samples.Email("expired");
        await Html.PostFormAsync(client, "/cuenta/registro", "/cuenta/registro", RegisterForm(email));
        var link = await LinkFromOutboxAsync(email, "verificar-correo");
        app.Clock.Fixed = DateTime.UtcNow.AddHours(25);
        try
        {
            Assert.Contains("Este enlace ya venció o ya se usó", await client.GetStringAsync(link));
        }
        finally
        {
            app.Clock.Fixed = null;
        }
    }

    [Fact]
    public async Task Forgot_password_shows_same_message_for_unknown_email_and_reset_revokes_sessions()
    {
        var email = Samples.Email("reset");
        await app.CreateUserAsync(email);
        var otherDevice = app.CreateBrowser();
        await Html.LoginAsync(otherDevice, email);

        var unknown = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/olvide-contrasena", "/cuenta/olvide-contrasena", new Dictionary<string, string> { ["Email"] = Samples.Email("ghost") });
        var known = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/olvide-contrasena", "/cuenta/olvide-contrasena", new Dictionary<string, string> { ["Email"] = email });
        const string message = "Si el correo corresponde a una cuenta";
        Assert.Contains(message, await unknown.Content.ReadAsStringAsync());
        Assert.Contains(message, await known.Content.ReadAsStringAsync());

        var link = await LinkFromOutboxAsync(email, "restablecer");
        var token = Uri.UnescapeDataString(link.Split("token=")[1]);
        var client = app.CreateBrowser();
        var reset = await Html.PostFormAsync(client, link, "/cuenta/restablecer", new Dictionary<string, string>
        {
            ["Token"] = token,
            ["NewPassword"] = "Nueva-Clave-Muy-Segura-9",
            ["ConfirmPassword"] = "Nueva-Clave-Muy-Segura-9"
        });
        Assert.Equal(HttpStatusCode.Redirect, reset.StatusCode);

        Assert.Equal(HttpStatusCode.Redirect, (await otherDevice.GetAsync("/perfil")).StatusCode);
        await Html.LoginAsync(app.CreateBrowser(), email, "Nueva-Clave-Muy-Segura-9");
        Assert.Contains("restablecer", (await LinkFromOutboxAsync(email, "restablecer")));
        var reuse = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/olvide-contrasena", "/cuenta/restablecer", new Dictionary<string, string>
        {
            ["Token"] = token,
            ["NewPassword"] = "Otra-Clave-Segura-77",
            ["ConfirmPassword"] = "Otra-Clave-Segura-77"
        });
        Assert.Contains(AccountRecoveryService.InvalidLinkMessage, await reuse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Changing_password_revokes_other_sessions_but_keeps_current()
    {
        var email = Samples.Email("chpwd");
        await app.CreateUserAsync(email);
        var current = app.CreateBrowser();
        var other = app.CreateBrowser();
        await Html.LoginAsync(current, email);
        await Html.LoginAsync(other, email);

        var wrong = await Html.PostFormAsync(current, "/perfil/seguridad", "/perfil/seguridad/contrasena", new Dictionary<string, string>
        {
            ["ChangePassword.CurrentPassword"] = "incorrecta-000",
            ["ChangePassword.NewPassword"] = "Cambiada-Clave-2026",
            ["ChangePassword.ConfirmPassword"] = "Cambiada-Clave-2026"
        });
        Assert.Contains("La contraseña actual no es correcta", await wrong.Content.ReadAsStringAsync());

        var ok = await Html.PostFormAsync(current, "/perfil/seguridad", "/perfil/seguridad/contrasena", new Dictionary<string, string>
        {
            ["ChangePassword.CurrentPassword"] = TestApp.DefaultPassword,
            ["ChangePassword.NewPassword"] = "Cambiada-Clave-2026",
            ["ChangePassword.ConfirmPassword"] = "Cambiada-Clave-2026"
        });
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await current.GetAsync("/perfil")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await other.GetAsync("/perfil")).StatusCode);
    }

    [Fact]
    public async Task Session_list_allows_revoking_another_device()
    {
        var email = Samples.Email("sessions");
        await app.CreateUserAsync(email);
        var current = app.CreateBrowser();
        var other = app.CreateBrowser();
        await Html.LoginAsync(current, email);
        await Html.LoginAsync(other, email);
        var otherSession = await app.WithDbAsync(db => db.UserSessions.Where(s => s.User.Email == email && s.RevokedAt == null).OrderByDescending(s => s.CreatedAt).Select(s => s.Id).FirstAsync());

        var page = await current.GetStringAsync("/perfil/seguridad");
        Assert.Contains("Esta sesión", page);
        var revoke = await Html.PostFormAsync(current, "/perfil/seguridad", $"/perfil/seguridad/sesiones/{otherSession}/cerrar", new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, revoke.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await other.GetAsync("/perfil")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await current.GetAsync("/perfil")).StatusCode);
    }

    [Fact]
    public async Task Deleting_account_anonymizes_user_and_allows_email_reuse()
    {
        var email = Samples.Email("delete");
        var userId = await app.CreateUserAsync(email);
        var business = await app.CreateBusinessAsync(userId);
        var client = app.CreateBrowser();
        await Html.LoginAsync(client, email);

        var wrong = await Html.PostFormAsync(client, "/perfil/eliminar", "/perfil/eliminar", new Dictionary<string, string> { ["password"] = "no-es-esta" });
        Assert.Contains("La contraseña no es correcta", await wrong.Content.ReadAsStringAsync());

        var response = await Html.PostFormAsync(client, "/perfil/eliminar", "/perfil/eliminar", new Dictionary<string, string> { ["password"] = TestApp.DefaultPassword });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var user = await app.WithDbAsync(db => db.Users.SingleAsync(u => u.Id == userId));
        Assert.Equal(UserStatus.Deleted, user.Status);
        Assert.DoesNotContain(email, user.Email);
        var owned = await app.WithDbAsync(db => db.Businesses.SingleAsync(b => b.Id == business.Id));
        Assert.Null(owned.OwnerId);
        Assert.Equal(LocalBusinessDirectory.Domain.Businesses.BusinessStatus.Unpublished, owned.Status);

        var login = await Html.PostFormAsync(app.CreateBrowser(), "/cuenta/ingresar", "/cuenta/ingresar", new Dictionary<string, string> { ["Email"] = email, ["Password"] = TestApp.DefaultPassword });
        Assert.Contains(AuthService.InvalidCredentialsMessage, await login.Content.ReadAsStringAsync());
        await app.CreateUserAsync(email);
    }

    private async Task<string> LinkFromOutboxAsync(string email, string pathFragment)
    {
        var body = await app.WithDbAsync(db => db.EmailMessages.Where(m => m.ToAddress == email && m.TextBody.Contains(pathFragment))
            .OrderByDescending(m => m.CreatedAt).Select(m => m.TextBody).FirstAsync());
        var url = Regex.Match(body, @"https://localhost(/cuenta/[^\s]+)").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(url));
        return url;
    }

    private static async Task<string> GetAuthCookieAsync(HttpClient client)
    {
        // El HttpClient de pruebas gestiona cookies; se obtiene la cookie vigente tras una respuesta autenticada.
        var response = await client.GetAsync("/perfil");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookies = CookieJar.Get(client);
        return cookies;
    }
}

/// <summary>Acceso al contenedor de cookies del cliente de pruebas.</summary>
internal static class CookieJar
{
    public static string Get(HttpClient client)
    {
        var handler = GetHandler(client);
        var container = handler.GetType().GetProperty("Container")?.GetValue(handler) as CookieContainer
                        ?? throw new InvalidOperationException("No se encontró el contenedor de cookies.");
        var cookie = container.GetCookies(new Uri("https://localhost/"))["__Host-lbd.auth"] ?? throw new InvalidOperationException("Sin cookie de autenticación.");
        return $"{cookie.Name}={cookie.Value}";
    }

    private static object GetHandler(HttpClient client)
    {
        var field = typeof(HttpMessageInvoker).GetField("_handler", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var handler = field.GetValue(client)!;
        while (handler.GetType().Name != "CookieContainerHandler")
        {
            handler = handler.GetType().GetProperty("InnerHandler")!.GetValue(handler)!;
        }

        return handler;
    }
}
