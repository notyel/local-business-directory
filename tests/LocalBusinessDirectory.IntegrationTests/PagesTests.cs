using System.Net;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>Renderizado de páginas públicas y privadas, y reglas antispam.</summary>
[TestClass]
public sealed class PagesTests : AppTestBase<TestApp>
{
    [TestMethod]
    [DataRow("/")]
    [DataRow("/buscar")]
    [DataRow("/categorias")]
    [DataRow("/categorias/restaurantes-y-comida")]
    [DataRow("/directorio")]
    [DataRow("/planes")]
    [DataRow("/privacidad")]
    [DataRow("/terminos")]
    [DataRow("/cuenta/registro")]
    [DataRow("/cuenta/ingresar")]
    [DataRow("/cuenta/olvide-contrasena")]
    [DataRow("/cuenta/restablecer?token=invalido")]
    public async Task Public_pages_render(string url)
    {
        var response = await App.CreateBrowser().GetAsync(url);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>", html);
        Assert.Contains("</html>", html);
    }

    [TestMethod]
    public async Task Each_view_loads_its_own_styles_and_scripts_as_a_single_bundle()
    {
        var browser = App.CreateBrowser();
        var home = await browser.GetStringAsync("/");

        // Fuera de desarrollo, las hojas de la vista llegan unidas en /bundles/{hash}.css, servido como CSS inmutable.
        var bundle = System.Text.RegularExpressions.Regex.Match(home, "href=\"(/bundles/[0-9a-f]{16}\\.css)\"").Groups[1].Value;
        Assert.AreNotEqual(string.Empty, bundle);
        var response = await browser.GetAsync(bundle);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/css", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("immutable", response.Headers.CacheControl?.ToString() ?? string.Empty);
        var css = await response.Content.ReadAsStringAsync();
        Assert.Contains(".card-gallery", css);
        Assert.Contains(".searchbar", css);
        Assert.DoesNotContain(".filters-panel", css);
        Assert.AreEqual(HttpStatusCode.NotFound, (await browser.GetAsync("/bundles/0000000000000000.css")).StatusCode);

        // Módulos de la vista con nonce; nada de JavaScript en línea más allá del importmap y el JSON-LD.
        Assert.Contains("<script type=\"module\" src=\"/js/features/card-gallery.js?v=", home);
        Assert.DoesNotContain("src=\"/js/features/filters.js", home); // el importmap lo nombra, pero no se descarga
        var inlineScripts = System.Text.RegularExpressions.Regex.Matches(home, "<script(?![^>]*\\bsrc=)(?![^>]*application/ld\\+json)(?![^>]*importmap)[^>]*>");
        Assert.IsEmpty(inlineScripts);
    }

    [TestMethod]
    [DataRow("/no-existe-esta-pagina", HttpStatusCode.NotFound)]
    [DataRow("/admin", HttpStatusCode.Forbidden)]
    public async Task Error_pages_use_the_same_csp_nonce_as_the_header(string url, HttpStatusCode expected)
    {
        var browser = App.CreateBrowser();
        if (expected == HttpStatusCode.Forbidden)
        {
            var email = Samples.Email("csp");
            await App.CreateUserAsync(email);
            await Html.LoginAsync(browser, email);
        }

        var response = await browser.GetAsync(url);
        Assert.AreEqual(expected, response.StatusCode);

        // La página de error se renderiza al re-ejecutar la petición: sus scripts deben llevar el nonce de la cabecera.
        var csp = string.Join(";", response.Headers.GetValues("Content-Security-Policy"));
        var headerNonce = System.Text.RegularExpressions.Regex.Match(csp, "'nonce-([0-9A-F]+)'").Groups[1].Value;
        Assert.AreNotEqual(string.Empty, headerNonce);
        var html = await response.Content.ReadAsStringAsync();
        var pageNonces = System.Text.RegularExpressions.Regex.Matches(html, "nonce=\"([0-9A-F]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        CollectionAssert.AreEqual(new[] { headerNonce }, pageNonces.ToArray());
    }

    [TestMethod]
    public async Task Private_pages_require_login_and_render_for_users()
    {
        string[] pages = ["/perfil", "/perfil/seguridad", "/perfil/eliminar", "/perfil/resenas", "/favoritos", "/mis-pagos", "/mis-negocios", "/mis-negocios/registrar"];
        foreach (var page in pages)
        {
            var anonymous = await App.CreateBrowser().GetAsync(page);
            Assert.AreEqual(HttpStatusCode.Redirect, anonymous.StatusCode);
        }

        var email = Samples.Email("pages");
        await App.CreateUserAsync(email);
        var client = App.CreateBrowser();
        await Html.LoginAsync(client, email);
        foreach (var page in pages)
        {
            var response = await client.GetAsync(page);
            Assert.IsTrue(response.StatusCode == HttpStatusCode.OK, $"{page} devolvió {(int)response.StatusCode}");
        }
    }

    [TestMethod]
    public async Task Users_can_register_at_most_ten_businesses_per_day()
    {
        var ownerId = await App.CreateUserAsync(Samples.Email("spam"));
        for (var i = 0; i < BusinessService.MaxRegistrationsPerDay; i++)
        {
            await App.CreateBusinessAsync(ownerId, b => { b.Latitude = 10.30 + i * 0.01; b.Longitude = -75.40; });
        }

        await using var scope = App.Scope();
        var input = Samples.Business();
        input.PrimaryCategoryId = await App.CategoryIdAsync("restaurantes");
        var result = await scope.ServiceProvider.GetRequiredService<IBusinessService>().RegisterAsync(new Actor(ownerId, false), input);
        Assert.IsFalse(result.Succeeded);
        Assert.Contains("límite de 10 negocios", result.FirstError);
    }
}
