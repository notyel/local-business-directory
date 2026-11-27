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
