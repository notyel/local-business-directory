using System.Net;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>Renderizado de páginas públicas y privadas, y reglas antispam.</summary>
[Collection(AppCollection.Name)]
public sealed class PagesTests(TestApp app)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/buscar")]
    [InlineData("/categorias")]
    [InlineData("/categorias/restaurantes-y-comida")]
    [InlineData("/directorio")]
    [InlineData("/planes")]
    [InlineData("/privacidad")]
    [InlineData("/terminos")]
    [InlineData("/cuenta/registro")]
    [InlineData("/cuenta/ingresar")]
    [InlineData("/cuenta/olvide-contrasena")]
    [InlineData("/cuenta/restablecer?token=invalido")]
    public async Task Public_pages_render(string url)
    {
        var response = await app.CreateBrowser().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>", html);
        Assert.Contains("</html>", html);
    }

    [Fact]
    public async Task Each_view_loads_its_own_styles_and_scripts_as_a_single_bundle()
    {
        var browser = app.CreateBrowser();
        var home = await browser.GetStringAsync("/");

        // Fuera de desarrollo, las hojas de la vista llegan unidas en /bundles/{hash}.css, servido como CSS inmutable.
        var bundle = System.Text.RegularExpressions.Regex.Match(home, "href=\"(/bundles/[0-9a-f]{16}\\.css)\"").Groups[1].Value;
        Assert.NotEmpty(bundle);
        var response = await browser.GetAsync(bundle);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/css", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("immutable", response.Headers.CacheControl?.ToString());
        var css = await response.Content.ReadAsStringAsync();
        Assert.Contains(".card-gallery", css);
        Assert.Contains(".searchbar", css);
        Assert.DoesNotContain(".filters-panel", css);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/bundles/0000000000000000.css")).StatusCode);

        // Módulos de la vista con nonce; nada de JavaScript en línea más allá del importmap y el JSON-LD.
        Assert.Contains("<script type=\"module\" src=\"/js/features/card-gallery.js?v=", home);
        Assert.DoesNotContain("src=\"/js/features/filters.js", home); // el importmap lo nombra, pero no se descarga
        var inlineScripts = System.Text.RegularExpressions.Regex.Matches(home, "<script(?![^>]*\\bsrc=)(?![^>]*application/ld\\+json)(?![^>]*importmap)[^>]*>");
        Assert.Empty(inlineScripts);
    }

    [Theory]
    [InlineData("/no-existe-esta-pagina", HttpStatusCode.NotFound)]
    [InlineData("/admin", HttpStatusCode.Forbidden)]
    public async Task Error_pages_use_the_same_csp_nonce_as_the_header(string url, HttpStatusCode expected)
    {
        var browser = app.CreateBrowser();
        if (expected == HttpStatusCode.Forbidden)
        {
            var email = Samples.Email("csp");
            await app.CreateUserAsync(email);
            await Html.LoginAsync(browser, email);
        }

        var response = await browser.GetAsync(url);
        Assert.Equal(expected, response.StatusCode);

        // La página de error se renderiza al re-ejecutar la petición: sus scripts deben llevar el nonce de la cabecera.
        var csp = string.Join(";", response.Headers.GetValues("Content-Security-Policy"));
        var headerNonce = System.Text.RegularExpressions.Regex.Match(csp, "'nonce-([0-9A-F]+)'").Groups[1].Value;
        Assert.NotEmpty(headerNonce);
        var html = await response.Content.ReadAsStringAsync();
        var pageNonces = System.Text.RegularExpressions.Regex.Matches(html, "nonce=\"([0-9A-F]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.Equal([headerNonce], pageNonces);
    }

    [Fact]
    public async Task Private_pages_require_login_and_render_for_users()
    {
        string[] pages = ["/perfil", "/perfil/seguridad", "/perfil/eliminar", "/perfil/resenas", "/favoritos", "/mis-pagos", "/mis-negocios", "/mis-negocios/registrar"];
        foreach (var page in pages)
        {
            var anonymous = await app.CreateBrowser().GetAsync(page);
            Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);
        }

        var email = Samples.Email("pages");
        await app.CreateUserAsync(email);
        var client = app.CreateBrowser();
        await Html.LoginAsync(client, email);
        foreach (var page in pages)
        {
            var response = await client.GetAsync(page);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{page} devolvió {(int)response.StatusCode}");
        }
    }

    [Fact]
    public async Task Users_can_register_at_most_ten_businesses_per_day()
    {
        var ownerId = await app.CreateUserAsync(Samples.Email("spam"));
        for (var i = 0; i < BusinessService.MaxRegistrationsPerDay; i++)
        {
            await app.CreateBusinessAsync(ownerId, b => { b.Latitude = 10.30 + i * 0.01; b.Longitude = -75.40; });
        }

        await using var scope = app.Scope();
        var input = Samples.Business();
        input.PrimaryCategoryId = await app.CategoryIdAsync("restaurantes");
        var result = await scope.ServiceProvider.GetRequiredService<IBusinessService>().RegisterAsync(new Actor(ownerId, false), input);
        Assert.False(result.Succeeded);
        Assert.Contains("límite de 10 negocios", result.FirstError);
    }
}
