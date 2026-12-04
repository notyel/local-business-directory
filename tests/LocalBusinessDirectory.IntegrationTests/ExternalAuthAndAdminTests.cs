using System.Net;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>US-005 (autenticación externa) y US-008 (administración base).</summary>
[TestClass]
public sealed class ExternalAuthAndAdminTests : AppTestBase<TestApp>
{
    private async Task<Result<ExternalSignInResult>> SignInExternalAsync(ExternalIdentity identity)
    {
        await using var scope = App.Scope();
        return await scope.ServiceProvider.GetRequiredService<IExternalAuthService>().SignInAsync(identity, false, RequestContext.Empty);
    }

    [TestMethod]
    public async Task New_external_identity_creates_verified_user_only_when_provider_verifies_email()
    {
        var verifiedEmail = Samples.Email("google");
        var result = await SignInExternalAsync(new ExternalIdentity("Google", Guid.NewGuid().ToString(), verifiedEmail, true, "Gina Google"));
        Assert.AreEqual(ExternalSignInStatus.SignedIn, result.Value!.Status);
        Assert.IsTrue(result.Value.IsNewUser);
        Assert.AreEqual("Google", await App.WithDbAsync(db => db.UserSessions.Where(s => s.Id == result.Value.User!.SessionId).Select(s => s.AuthMethod).SingleAsync()));
        Assert.IsNotNull(await App.WithDbAsync(db => db.Users.Where(u => u.Email == verifiedEmail).Select(u => u.EmailVerifiedAt).SingleAsync()));

        var unverifiedEmail = Samples.Email("facebook");
        var second = await SignInExternalAsync(new ExternalIdentity("Facebook", Guid.NewGuid().ToString(), unverifiedEmail, false, null));
        Assert.AreEqual(ExternalSignInStatus.SignedIn, second.Value!.Status);
        Assert.IsNull(await App.WithDbAsync(db => db.Users.Where(u => u.Email == unverifiedEmail).Select(u => u.EmailVerifiedAt).SingleAsync()));
    }

    [TestMethod]
    public async Task Existing_external_login_signs_in_the_same_user()
    {
        var key = Guid.NewGuid().ToString();
        var email = Samples.Email("repeat");
        var first = await SignInExternalAsync(new ExternalIdentity("Google", key, email, true, "R"));
        var second = await SignInExternalAsync(new ExternalIdentity("Google", key, "otro@correo.test", true, "R"));
        Assert.AreEqual(first.Value!.User!.UserId, second.Value!.User!.UserId);
        Assert.IsFalse(second.Value.IsNewUser);
    }

    [TestMethod]
    public async Task Auto_link_by_email_requires_both_sides_verified()
    {
        var verifiedLocal = Samples.Email("link-ok");
        var localId = await App.CreateUserAsync(verifiedLocal);
        var linked = await SignInExternalAsync(new ExternalIdentity("Google", Guid.NewGuid().ToString(), verifiedLocal, true, null));
        Assert.AreEqual(ExternalSignInStatus.SignedIn, linked.Value!.Status);
        Assert.AreEqual(localId, linked.Value.User!.UserId);

        var notVerifiedByProvider = await SignInExternalAsync(new ExternalIdentity("Microsoft", Guid.NewGuid().ToString(), verifiedLocal, false, null));
        Assert.AreEqual(ExternalSignInStatus.RequiresLocalLogin, notVerifiedByProvider.Value!.Status);

        var unverifiedLocal = Samples.Email("link-no");
        await App.CreateUserAsync(unverifiedLocal, verified: false);
        var blocked = await SignInExternalAsync(new ExternalIdentity("Google", Guid.NewGuid().ToString(), unverifiedLocal, true, null));
        Assert.AreEqual(ExternalSignInStatus.RequiresLocalLogin, blocked.Value!.Status);
        Assert.AreEqual(0, await App.WithDbAsync(db => db.ExternalLogins.CountAsync(l => l.ProviderEmail == unverifiedLocal)));
    }

    [TestMethod]
    public async Task Blocked_user_cannot_sign_in_with_external_provider()
    {
        var email = Samples.Email("ext-blocked");
        var key = Guid.NewGuid().ToString();
        var first = await SignInExternalAsync(new ExternalIdentity("Google", key, email, true, null));
        await App.WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.Id == first.Value!.User!.UserId);
            user.Status = UserStatus.Blocked;
            await db.SaveChangesAsync();
        });
        var again = await SignInExternalAsync(new ExternalIdentity("Google", key, email, true, null));
        Assert.AreEqual(ExternalSignInStatus.Blocked, again.Value!.Status);
    }

    [TestMethod]
    public async Task Cannot_unlink_the_only_access_method_but_can_after_setting_password()
    {
        var email = Samples.Email("unlink");
        var signIn = await SignInExternalAsync(new ExternalIdentity("Google", Guid.NewGuid().ToString(), email, true, null));
        var userId = signIn.Value!.User!.UserId;
        await using var scope = App.Scope();
        var service = scope.ServiceProvider.GetRequiredService<IExternalAuthService>();
        var denied = await service.UnlinkAsync(userId, "Google");
        Assert.IsFalse(denied.Succeeded);
        Assert.Contains("único método de acceso", denied.FirstError);

        var profile = scope.ServiceProvider.GetRequiredService<IProfileService>();
        var set = await profile.ChangePasswordAsync(userId, Guid.Empty, new ChangePasswordInput { NewPassword = "Clave-Nueva-Externa-1", ConfirmPassword = "Clave-Nueva-Externa-1" });
        Assert.IsTrue(set.Succeeded, set.FirstError);
        Assert.IsTrue((await service.UnlinkAsync(userId, "Google")).Succeeded);
    }

    [TestMethod]
    public async Task Login_page_hides_external_buttons_when_no_provider_is_configured()
    {
        var html = await App.CreateBrowser().GetStringAsync("/cuenta/ingresar");
        Assert.DoesNotContain("Continuar con Google", html);
    }

    [TestMethod]
    public async Task Admin_area_requires_admin_role()
    {
        var anonymous = await App.CreateBrowser().GetAsync("/admin");
        Assert.AreEqual(HttpStatusCode.Redirect, anonymous.StatusCode);
        Assert.Contains("/cuenta/ingresar", anonymous.Headers.Location!.ToString());

        var email = Samples.Email("noadmin");
        await App.CreateUserAsync(email);
        var user = App.CreateBrowser();
        await Html.LoginAsync(user, email);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await user.GetAsync("/admin")).StatusCode);

        await App.EnsureAdminAsync();
        var admin = App.CreateBrowser();
        await Html.LoginAsync(admin, TestApp.AdminEmail);
        var dashboard = await admin.GetAsync("/admin");
        Assert.AreEqual(HttpStatusCode.OK, dashboard.StatusCode);
        Assert.Contains("Administración", await dashboard.Content.ReadAsStringAsync());
        foreach (var page in new[] { "/admin/usuarios", "/admin/negocios", "/admin/resenas", "/admin/reportes", "/admin/reclamaciones", "/admin/categorias", "/admin/categorias/nueva", "/admin/facturacion", "/admin/facturacion/planes", "/admin/facturacion/planes/nuevo", "/admin/facturacion/ofertas/nueva", "/admin/anuncios", "/admin/anuncios/nuevo", "/admin/auditoria" })
        {
            var response = await admin.GetAsync(page);
            Assert.IsTrue(response.StatusCode == HttpStatusCode.OK, $"{page} devolvió {(int)response.StatusCode}");
        }
    }

    [TestMethod]
    public async Task Blocking_user_revokes_sessions_and_is_audited()
    {
        var adminId = await App.EnsureAdminAsync();
        var email = Samples.Email("toblock");
        var userId = await App.CreateUserAsync(email);
        var userBrowser = App.CreateBrowser();
        await Html.LoginAsync(userBrowser, email);

        var admin = App.CreateBrowser();
        await Html.LoginAsync(admin, TestApp.AdminEmail);
        var response = await Html.PostFormAsync(admin, "/admin/usuarios", $"/admin/usuarios/{userId}/bloquear", new Dictionary<string, string>());
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);

        Assert.AreEqual(HttpStatusCode.Redirect, (await userBrowser.GetAsync("/perfil")).StatusCode);
        Assert.IsTrue(await App.WithDbAsync(db => db.AuditLogs.AnyAsync(a => a.Action == "user.block" && a.EntityId == userId.ToString() && a.UserId == adminId)));

        var auditPage = await admin.GetStringAsync("/admin/auditoria?accion=user.block");
        Assert.Contains("user.block", auditPage);
    }

    [TestMethod]
    public async Task Last_admin_cannot_remove_own_role_or_block_self()
    {
        var adminId = await App.EnsureAdminAsync();
        await using var scope = App.Scope();
        var service = scope.ServiceProvider.GetRequiredService<IAdminUserService>();
        var actor = new Actor(adminId, true);
        Assert.IsFalse((await service.SetAdminAsync(actor, adminId, false)).Succeeded);
        Assert.IsFalse((await service.BlockAsync(actor, adminId)).Succeeded);
    }

    [TestMethod]
    public async Task Granting_admin_requires_verified_email_and_updates_claims()
    {
        var adminId = await App.EnsureAdminAsync();
        var email = Samples.Email("newadmin");
        var userId = await App.CreateUserAsync(email);
        var browser = App.CreateBrowser();
        await Html.LoginAsync(browser, email);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await browser.GetAsync("/admin")).StatusCode);

        await using (var scope = App.Scope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IAdminUserService>();
            Assert.IsTrue((await service.SetAdminAsync(new Actor(adminId, true), userId, true)).Succeeded);
        }

        Assert.AreEqual(HttpStatusCode.OK, (await browser.GetAsync("/admin")).StatusCode);
    }
}

public sealed class RateLimitedApp() : TestApp(new Dictionary<string, string?> { ["Security:AuthRequestsPerMinute"] = "3" });

[TestClass]
public sealed class RateLimitTests : AppTestBase<RateLimitedApp>
{
    [TestMethod]
    public async Task Auth_endpoints_return_429_after_limit_per_minute()
    {
        var client = App.CreateBrowser();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
        {
            var response = await Html.PostFormAsync(client, "/cuenta/ingresar", "/cuenta/ingresar", new Dictionary<string, string>
            {
                ["Email"] = "nadie@pruebas.test",
                ["Password"] = "Contraseña-123456"
            });
            statuses.Add(response.StatusCode);
        }

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
        Assert.AreEqual(HttpStatusCode.OK, statuses[0]);
    }
}

public sealed class ExternalProvidersApp() : TestApp(new Dictionary<string, string?>
{
    ["Authentication:Google:ClientId"] = "client-id-de-prueba",
    ["Authentication:Google:ClientSecret"] = "secreto-de-prueba"
});

[TestClass]
public sealed class ExternalProviderTests : AppTestBase<ExternalProvidersApp>
{
    [TestMethod]
    public async Task Configured_provider_shows_button_and_challenge_redirects_to_google_with_pkce()
    {
        var client = App.CreateBrowser();
        var html = await client.GetStringAsync("/cuenta/ingresar");
        Assert.Contains("Continuar con Google", html);
        Assert.DoesNotContain("Continuar con Facebook", html);

        var challenge = await Html.PostFormAsync(client, "/cuenta/ingresar", "/cuenta/externo/Google", new Dictionary<string, string>());
        Assert.AreEqual(HttpStatusCode.Redirect, challenge.StatusCode);
        var location = challenge.Headers.Location!.ToString();
        Assert.StartsWith("https://accounts.google.com/", location);
        Assert.Contains("code_challenge=", location);
        Assert.Contains("state=", location);

        var unknown = await Html.PostFormAsync(client, "/cuenta/ingresar", "/cuenta/externo/Facebook", new Dictionary<string, string>());
        Assert.AreEqual(HttpStatusCode.NotFound, unknown.StatusCode);
    }
}
