using System.Net;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>Aplicación de pruebas con un banco de fotos libres falso (sin red).</summary>
public sealed class FreePhotosApp : TestApp
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton(FreePhotoSourceMock.Create().Object));
    }
}

/// <summary>Banco de fotos simulado: una foto publicable y otra con licencia no comercial.</summary>
public static class FreePhotoSourceMock
{
    public static readonly FreePhotoCandidate Allowed = new("File:Torre del Reloj, Cartagena 01.jpg", "File:Torre del Reloj, Cartagena 01.jpg",
        "https://thumb.wikimedia.org/t/330px-Torre.jpg", "https://thumb.wikimedia.org/t/1280px-Torre.jpg", 1280, 853,
        "Bernard Gagnon", "CC BY-SA 4.0", null, "https://commons.wikimedia.org/wiki/File:Torre_del_Reloj,_Cartagena_01.jpg", "Wikimedia Commons");

    public static readonly FreePhotoCandidate NonCommercial = Allowed with
    {
        Id = "File:Reloj NC.jpg", Title = "File:Reloj NC.jpg", License = "CC BY-NC 2.0",
        SourcePageUrl = "https://commons.wikimedia.org/wiki/File:Reloj_NC.jpg"
    };

    public static Mock<IFreePhotoSource> Create()
    {
        // Basta la firma JPEG para la validación del servicio.
        var bytes = new byte[256];
        bytes[0] = 0xFF;
        bytes[1] = 0xD8;
        bytes[2] = 0xFF;

        var mock = new Mock<IFreePhotoSource>(MockBehavior.Strict);
        mock.Setup(s => s.SearchAsync(It.IsAny<string>(), It.IsAny<double?>(), It.IsAny<double?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Allowed, NonCommercial]);
        mock.Setup(s => s.GetManyAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<string> ids, CancellationToken _) => new[] { Allowed, NonCommercial }.Where(c => ids.Contains(c.Id)).ToList());
        mock.Setup(s => s.DownloadAsync(It.IsAny<FreePhotoCandidate>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream(bytes));
        return mock;
    }
}

[TestClass]
public sealed class PlaceFreePhotosTests : AppTestBase<FreePhotosApp>
{
    [TestMethod]
    public async Task Admin_imports_free_photos_into_a_place_with_credits_shown_on_its_profile()
    {
        var adminId = await App.EnsureAdminAsync();
        var place = await App.CreateBusinessAsync(adminId, b =>
        {
            b.Kind = ListingKind.Place;
            b.Name = Samples.UniqueName("Torre del Reloj");
        }, asAdmin: true);
        var client = App.CreateBrowser();
        await Html.LoginAsync(client, TestApp.AdminEmail);

        var galleryUrl = $"/mis-negocios/{place.Id}/galeria?fotos-libres=true";
        var html = await client.GetStringAsync(galleryUrl);
        Assert.Contains("Fotos con licencia libre", html);
        Assert.Contains("Bernard Gagnon", html);
        Assert.DoesNotContain("File:Reloj NC.jpg", html); // licencia no comercial: no se ofrece
        Assert.Contains($"de {PlaceGallery.MaxPhotos} fotos", html);
        Assert.DoesNotContain("Mejorar plan", html);

        var response = await Html.PostFormAsync(client, galleryUrl, $"/mis-negocios/{place.Id}/galeria/fotos-libres", new Dictionary<string, string>
        {
            ["photo"] = FreePhotoSourceMock.Allowed.Id
        });
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);

        var image = await App.WithDbAsync(db => db.BusinessImages.SingleAsync(i => i.BusinessId == place.Id && i.Kind == ImageKind.Gallery));
        Assert.AreEqual("Torre del Reloj, Cartagena", image.Caption);
        Assert.AreEqual("Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons", image.Credit);
        Assert.AreEqual(FreePhotoSourceMock.Allowed.SourcePageUrl, image.SourceUrl);

        // Ya importada: no vuelve a ofrecerse.
        Assert.DoesNotContain("value=\"File:Torre del Reloj, Cartagena 01.jpg\"", await client.GetStringAsync(galleryUrl));

        var profile = await App.CreateBrowser().GetStringAsync($"/lugares/{place.Slug}");
        Assert.Contains("Créditos de las fotos", profile);
        Assert.Contains("Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons", profile);
        Assert.Contains(FreePhotoSourceMock.Allowed.SourcePageUrl, profile);
    }

    [TestMethod]
    public async Task Free_photo_import_is_only_for_places()
    {
        var owner = await App.CreateUserAsync(Samples.Email("free-photos-owner"));
        var business = await App.CreateBusinessAsync(owner);
        var client = App.CreateBrowser();
        await Html.LoginAsync(client, (await App.WithDbAsync(db => db.Users.Where(u => u.Id == owner).Select(u => u.Email).SingleAsync())));

        var galleryUrl = $"/mis-negocios/{business.Id}/galeria?fotos-libres=true";
        Assert.DoesNotContain("Fotos con licencia libre", await client.GetStringAsync(galleryUrl));
        var response = await Html.PostFormAsync(client, galleryUrl, $"/mis-negocios/{business.Id}/galeria/fotos-libres", new Dictionary<string, string>
        {
            ["photo"] = FreePhotoSourceMock.Allowed.Id
        });
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }
}
