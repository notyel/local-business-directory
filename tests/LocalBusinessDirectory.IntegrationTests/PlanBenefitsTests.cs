using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Seo;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>
/// Beneficios de los planes de pago: fotos de productos (0 / 1 / 5), reseñas con fotos, plantillas de galería
/// (1 / 2 / 4) y visibilidad en buscadores.
/// </summary>
[Collection(AppCollection.Name)]
public sealed class PlanBenefitsTests(TestApp app)
{
    private static ImageUpload Png() => new(new MemoryStream(BusinessTests.TinyPng), BusinessTests.TinyPng.Length, null);

    private async Task<Guid> AddServiceAsync(Guid ownerId, Guid businessId, string name)
    {
        await using var scope = app.Scope();
        var result = await scope.ServiceProvider.GetRequiredService<IBusinessService>()
            .AddServiceAsync(new Actor(ownerId, false), businessId, new ServiceInput { Name = name, PriceFrom = 12_000 });
        Assert.True(result.Succeeded, result.FirstError);
        return await app.WithDbAsync(db => db.BusinessServices.Where(s => s.BusinessId == businessId && s.Name == name).Select(s => s.Id).SingleAsync());
    }

    private async Task<Result> UploadProductPhotoAsync(Guid ownerId, Guid businessId, Guid serviceId)
    {
        await using var scope = app.Scope();
        return await scope.ServiceProvider.GetRequiredService<IGalleryService>().UploadServiceImageAsync(new Actor(ownerId, false), businessId, serviceId, Png());
    }

    private async Task<Result> SetLayoutAsync(Guid ownerId, Guid businessId, GalleryLayout layout)
    {
        await using var scope = app.Scope();
        return await scope.ServiceProvider.GetRequiredService<IGalleryService>().SetLayoutAsync(new Actor(ownerId, false), businessId, layout);
    }

    [Fact]
    public async Task Product_photos_depend_on_the_plan()
    {
        var owner = await app.CreateUserAsync(Samples.Email("pp-owner"));
        var business = await app.CreateBusinessAsync(owner);
        var latte = await AddServiceAsync(owner, business.Id, "Latte de la casa");

        var free = await UploadProductPhotoAsync(owner, business.Id, latte);
        Assert.False(free.Succeeded);
        Assert.Contains("planes de pago", free.FirstError);

        await app.ActivatePlanAsync(owner, business.Id, "profesional");
        Assert.True((await UploadProductPhotoAsync(owner, business.Id, latte)).Succeeded);
        var second = await UploadProductPhotoAsync(owner, business.Id, latte);
        Assert.False(second.Succeeded);
        Assert.Contains("1 foto", second.FirstError);

        await app.ActivatePlanAsync(owner, business.Id, "premium");
        for (var i = 0; i < 4; i++)
        {
            Assert.True((await UploadProductPhotoAsync(owner, business.Id, latte)).Succeeded);
        }

        Assert.False((await UploadProductPhotoAsync(owner, business.Id, latte)).Succeeded); // máximo 5
        var keys = await app.WithDbAsync(db => db.OfferingImages.Where(i => i.OfferingId == latte).Select(i => i.StorageKey).ToListAsync());
        Assert.Equal(5, keys.Count);
        Assert.All(keys, k => Assert.True(File.Exists(Path.Combine(app.StorageRoot, k))));

        var html = await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        // La ficha muestra la primera foto; las otras 4 quedan en el mismo grupo del visor.
        Assert.Equal(5, html.Split($"data-photo-viewer=\"producto-{latte}\"").Length - 1);
        Assert.Contains("class=\"menu-tile-count\"", html);

        // Borrar el producto borra sus fotos del almacenamiento.
        await using (var scope = app.Scope())
        {
            Assert.True((await scope.ServiceProvider.GetRequiredService<IBusinessService>().DeleteServiceAsync(new Actor(owner, false), business.Id, latte)).Succeeded);
        }

        Assert.All(keys, k => Assert.False(File.Exists(Path.Combine(app.StorageRoot, k))));
    }

    [Fact]
    public async Task Review_photos_require_an_active_plan()
    {
        var owner = await app.CreateUserAsync(Samples.Email("rp-owner"));
        var business = await app.CreateBusinessAsync(owner);
        var visitor = await app.CreateUserAsync(Samples.Email("rp-visitor"));

        await using (var scope = app.Scope())
        {
            var reviews = scope.ServiceProvider.GetRequiredService<IReviewService>();
            var input = new ReviewInput { Rating = 5, Comment = "Muy buen café y atención rápida, volveré pronto." };
            var withPhoto = await reviews.SaveAsync(new Actor(visitor, false), business.Id, input, new ReviewPhotoChanges([Png()], []));
            Assert.False(withPhoto.Succeeded);
            Assert.Contains("reseñas con fotos", withPhoto.FirstError);
            Assert.True((await reviews.SaveAsync(new Actor(visitor, false), business.Id, input)).Succeeded); // sin fotos, sí
        }

        var browser = app.CreateBrowser();
        await Html.LoginAsync(browser, await app.WithDbAsync(db => db.Users.Where(u => u.Id == visitor).Select(u => u.Email).SingleAsync()));
        var page = await browser.GetStringAsync($"/negocios/{business.Slug}");
        Assert.DoesNotContain("name=\"photos\"", page);

        await app.ActivatePlanAsync(owner, business.Id);
        page = await browser.GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("name=\"photos\"", page);
        Assert.Contains("Opiniones y fotos", page);
    }

    [Fact]
    public async Task Gallery_layouts_unlock_with_each_plan()
    {
        var owner = await app.CreateUserAsync(Samples.Email("gl-owner"));
        var business = await app.CreateBusinessAsync(owner);
        await using (var scope = app.Scope())
        {
            Assert.True((await scope.ServiceProvider.GetRequiredService<IGalleryService>().UploadAsync(new Actor(owner, false), business.Id, ImageKind.Gallery, Png())).Succeeded);
        }

        Assert.True((await SetLayoutAsync(owner, business.Id, GalleryLayout.Grid)).Succeeded);
        Assert.False((await SetLayoutAsync(owner, business.Id, GalleryLayout.Mosaic)).Succeeded);

        await app.ActivatePlanAsync(owner, business.Id, "profesional");
        Assert.True((await SetLayoutAsync(owner, business.Id, GalleryLayout.Mosaic)).Succeeded);
        Assert.False((await SetLayoutAsync(owner, business.Id, GalleryLayout.Carousel)).Succeeded);
        Assert.Contains("class=\"gl-editorial", await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));

        await app.ActivatePlanAsync(owner, business.Id, "premium");
        Assert.True((await SetLayoutAsync(owner, business.Id, GalleryLayout.Spotlight)).Succeeded);
        Assert.Contains("data-gallery-spotlight", await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));
    }

    [Fact]
    public async Task Paid_plans_get_search_engine_visibility()
    {
        var owner = await app.CreateUserAsync(Samples.Email("seo-owner"));
        var business = await app.CreateBusinessAsync(owner);
        await AddServiceAsync(owner, business.Id, "Desayuno típico");

        var free = await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("<meta name=\"robots\" content=\"index,follow\" />", free);
        Assert.DoesNotContain("OfferCatalog", free);

        await app.ActivatePlanAsync(owner, business.Id);
        var paid = await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("max-image-preview:large", paid);
        Assert.Contains("OfferCatalog", paid);

        // Directo al servicio: el XML del sitemap se guarda en caché unos minutos y otras pruebas pudieron generarlo antes.
        await using var scope = app.Scope();
        var urls = await scope.ServiceProvider.GetRequiredService<ISeoService>().GetBusinessUrlsAsync(1);
        Assert.Equal(SeoService.PromotedPriority, urls.Single(u => u.Path.EndsWith(business.Slug, StringComparison.Ordinal)).Priority);
    }

    [Fact]
    public async Task Menu_categories_are_a_paid_benefit_and_group_the_public_menu()
    {
        var owner = await app.CreateUserAsync(Samples.Email("mc-owner"));
        var business = await app.CreateBusinessAsync(owner);
        var actor = new Actor(owner, false);
        await using var scope = app.Scope();
        var services = scope.ServiceProvider.GetRequiredService<IBusinessService>();
        var order = 0;
        async Task AddAsync(string name, string? group) =>
            Assert.True((await services.AddServiceAsync(actor, business.Id, new ServiceInput { Name = name, Description = group, PriceFrom = 5_000, SortOrder = order++ })).Succeeded);
        foreach (var (name, group) in new[] { ("Tinto 310 ml", "Bebidas"), ("Capuchino", "Bebidas"), ("Roll de canela", "Horneados"), ("Arepa con queso", "Horneados"), ("Torta de zanahoria", "Horneados") })
        {
            await AddAsync(name, group);
        }

        // Plan Gratis: sin categorías ni sugerencias.
        var free = await services.AddOfferingCategoryAsync(actor, business.Id, "Bebidas");
        Assert.False(free.Succeeded);
        Assert.Empty((await services.GetServicesAsync(actor, business.Id)).Value!.SuggestedCategories);

        await app.ActivatePlanAsync(owner, business.Id, "profesional");
        await AddAsync("Galleta", "Postres");
        await AddAsync("Brownie", null);
        var dto = (await services.GetServicesAsync(actor, business.Id)).Value!;
        Assert.Equal(15, dto.MaxCategories);
        Assert.Equal(["Bebidas", "Horneados"], dto.SuggestedCategories); // «Postres» aparece una sola vez

        var created = await services.CreateCategoriesFromDescriptionsAsync(actor, business.Id);
        Assert.True(created.Succeeded, created.FirstError);
        Assert.Equal(2, created.Value);
        dto = (await services.GetServicesAsync(actor, business.Id)).Value!;
        Assert.Equal(["Bebidas", "Horneados"], dto.Categories.Select(c => c.Name));
        Assert.Equal([2, 3], dto.Categories.Select(c => c.ServiceCount));
        Assert.All(dto.Services.Where(s => s.CategoryId is not null), s => Assert.Null(s.Description));

        // Nombres repetidos (sin importar tildes ni mayúsculas) no se aceptan.
        Assert.False((await services.AddOfferingCategoryAsync(actor, business.Id, "bebidas")).Succeeded);
        Assert.True((await services.AddOfferingCategoryAsync(actor, business.Id, "Postres")).Succeeded);
        dto = (await services.GetServicesAsync(actor, business.Id)).Value!;
        var postres = dto.Categories.Single(c => c.Name == "Postres").Id;
        var moved = await services.AssignOfferingsAsync(actor, business.Id, dto.Services.Where(s => s.Name is "Galleta" or "Brownie").Select(s => s.Id).ToList(), postres);
        Assert.Equal(2, moved.Value);

        // Postres sube al primer lugar.
        Assert.True((await services.MoveOfferingCategoryAsync(actor, business.Id, postres, -1)).Succeeded);
        Assert.True((await services.MoveOfferingCategoryAsync(actor, business.Id, postres, -1)).Succeeded);

        var page = await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}/menu");
        Assert.Contains("data-menu-section=\"cat-postres\"", page);
        Assert.True(page.IndexOf("cat-postres", StringComparison.Ordinal) < page.IndexOf("cat-bebidas", StringComparison.Ordinal));
        Assert.Contains("Ver los 7 productos y servicios", await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));

        // Al eliminar una categoría sus productos quedan sin categoría y se muestran en «Otros».
        Assert.True((await services.DeleteOfferingCategoryAsync(actor, business.Id, postres)).Succeeded);
        page = await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}/menu");
        Assert.Contains("data-menu-section=\"cat-otros\"", page);
        Assert.Equal(0, await app.WithDbAsync(db => db.OfferingCategories.CountAsync(c => c.Id == postres)));
    }
}
