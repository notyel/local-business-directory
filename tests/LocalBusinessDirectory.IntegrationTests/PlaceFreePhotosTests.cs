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
        builder.ConfigureTestServices(services => services.AddSingleton<IFreePhotoSource, FakeFreePhotoSource>());
    }
}

public sealed class FakeFreePhotoSource : IFreePhotoSource
{
    public static readonly FreePhotoCandidate Allowed = new("File:Torre del Reloj, Cartagena 01.jpg", "File:Torre del Reloj, Cartagena 01.jpg",
        "https://thumb.wikimedia.org/t/330px-Torre.jpg", "https://thumb.wikimedia.org/t/1280px-Torre.jpg", 1280, 853,
        "Bernard Gagnon", "CC BY-SA 4.0", null, "https://commons.wikimedia.org/wiki/File:Torre_del_Reloj,_Cartagena_01.jpg", "Wikimedia Commons");

    public static readonly FreePhotoCandidate NonCommercial = Allowed with
    {
        Id = "File:Reloj NC.jpg", Title = "File:Reloj NC.jpg", License = "CC BY-NC 2.0",
        SourcePageUrl = "https://commons.wikimedia.org/wiki/File:Reloj_NC.jpg"
    };

    public Task<IReadOnlyList<FreePhotoCandidate>> SearchAsync(string query, double? latitude, double? longitude, int limit, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FreePhotoCandidate>>([Allowed, NonCommercial]);

    public Task<IReadOnlyList<FreePhotoCandidate>> GetManyAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FreePhotoCandidate>>(new[] { Allowed, NonCommercial }.Where(c => ids.Contains(c.Id)).ToList());

    public Task<Stream?> DownloadAsync(FreePhotoCandidate candidate, CancellationToken cancellationToken = default)
    {
        // Basta la firma JPEG para la validación del servicio.
        var bytes = new byte[256];
        bytes[0] = 0xFF;
        bytes[1] = 0xD8;
        bytes[2] = 0xFF;
        return Task.FromResult<Stream?>(new MemoryStream(bytes));
    }
}

public sealed class PlaceFreePhotosTests(FreePhotosApp app) : IClassFixture<FreePhotosApp>
{
    [Fact]
    public async Task Admin_imports_free_photos_into_a_place_with_credits_shown_on_its_profile()
    {
        var adminId = await app.EnsureAdminAsync();
        var place = await app.CreateBusinessAsync(adminId, b =>
        {
            b.Kind = ListingKind.Place;
            b.Name = Samples.UniqueName("Torre del Reloj");
        }, asAdmin: true);
        var client = app.CreateBrowser();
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
            ["photo"] = FakeFreePhotoSource.Allowed.Id
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var image = await app.WithDbAsync(db => db.BusinessImages.SingleAsync(i => i.BusinessId == place.Id && i.Kind == ImageKind.Gallery));
        Assert.Equal("Torre del Reloj, Cartagena", image.Caption);
        Assert.Equal("Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons", image.Credit);
        Assert.Equal(FakeFreePhotoSource.Allowed.SourcePageUrl, image.SourceUrl);

        // Ya importada: no vuelve a ofrecerse.
        Assert.DoesNotContain("value=\"File:Torre del Reloj, Cartagena 01.jpg\"", await client.GetStringAsync(galleryUrl));

        var profile = await app.CreateBrowser().GetStringAsync($"/lugares/{place.Slug}");
        Assert.Contains("Créditos de las fotos", profile);
        Assert.Contains("Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons", profile);
        Assert.Contains(FakeFreePhotoSource.Allowed.SourcePageUrl, profile);
    }

    [Fact]
    public async Task Free_photo_import_is_only_for_places()
    {
        var owner = await app.CreateUserAsync(Samples.Email("free-photos-owner"));
        var business = await app.CreateBusinessAsync(owner);
        var client = app.CreateBrowser();
        await Html.LoginAsync(client, (await app.WithDbAsync(db => db.Users.Where(u => u.Id == owner).Select(u => u.Email).SingleAsync())));

        var galleryUrl = $"/mis-negocios/{business.Id}/galeria?fotos-libres=true";
        Assert.DoesNotContain("Fotos con licencia libre", await client.GetStringAsync(galleryUrl));
        var response = await Html.PostFormAsync(client, galleryUrl, $"/mis-negocios/{business.Id}/galeria/fotos-libres", new Dictionary<string, string>
        {
            ["photo"] = FakeFreePhotoSource.Allowed.Id
        });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
