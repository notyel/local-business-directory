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
[TestClass]
public sealed class PlanBenefitsTests : AppTestBase<TestApp>
{
    private static ImageUpload Png() => new(new MemoryStream(BusinessTests.TinyPng), BusinessTests.TinyPng.Length, null);

    private async Task<Guid> AddServiceAsync(Guid ownerId, Guid businessId, string name)
    {
        await using var scope = App.Scope();
        var result = await scope.ServiceProvider.GetRequiredService<IBusinessService>()
            .AddServiceAsync(new Actor(ownerId, false), businessId, new ServiceInput { Name = name, PriceFrom = 12_000 });
        Assert.IsTrue(result.Succeeded, result.FirstError);
        return await App.WithDbAsync(db => db.BusinessServices.Where(s => s.BusinessId == businessId && s.Name == name).Select(s => s.Id).SingleAsync());
    }

    private async Task<Result> UploadProductPhotoAsync(Guid ownerId, Guid businessId, Guid serviceId)
    {
        await using var scope = App.Scope();
        return await scope.ServiceProvider.GetRequiredService<IGalleryService>().UploadServiceImageAsync(new Actor(ownerId, false), businessId, serviceId, Png());
    }

    private async Task<Result> SetLayoutAsync(Guid ownerId, Guid businessId, GalleryLayout layout)
    {
        await using var scope = App.Scope();
        return await scope.ServiceProvider.GetRequiredService<IGalleryService>().SetLayoutAsync(new Actor(ownerId, false), businessId, layout);
    }

    [TestMethod]
    public async Task Product_photos_depend_on_the_plan()
    {
        var owner = await App.CreateUserAsync(Samples.Email("pp-owner"));
        var business = await App.CreateBusinessAsync(owner);
        var latte = await AddServiceAsync(owner, business.Id, "Latte de la casa");

        var free = await UploadProductPhotoAsync(owner, business.Id, latte);
        Assert.IsFalse(free.Succeeded);
        Assert.Contains("planes de pago", free.FirstError);

        await App.ActivatePlanAsync(owner, business.Id, "profesional");
        Assert.IsTrue((await UploadProductPhotoAsync(owner, business.Id, latte)).Succeeded);
        var second = await UploadProductPhotoAsync(owner, business.Id, latte);
        Assert.IsFalse(second.Succeeded);
        Assert.Contains("1 foto", second.FirstError);

        await App.ActivatePlanAsync(owner, business.Id, "premium");
        for (var i = 0; i < 4; i++)
        {
            Assert.IsTrue((await UploadProductPhotoAsync(owner, business.Id, latte)).Succeeded);
        }

        Assert.IsFalse((await UploadProductPhotoAsync(owner, business.Id, latte)).Succeeded); // máximo 5
        var keys = await App.WithDbAsync(db => db.OfferingImages.Where(i => i.OfferingId == latte).Select(i => i.StorageKey).ToListAsync());
        Assert.AreEqual(5, keys.Count);
        foreach (var k in keys)
        {
            Assert.IsTrue(File.Exists(Path.Combine(App.StorageRoot, k)));
        }

        var html = await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        // La ficha muestra la primera foto; las otras 4 quedan en el mismo grupo del visor.
        Assert.AreEqual(5, html.Split($"data-photo-viewer=\"producto-{latte}\"").Length - 1);
        Assert.Contains("class=\"menu-tile-count\"", html);

        // Borrar el producto borra sus fotos del almacenamiento.
        await using (var scope = App.Scope())
        {
            Assert.IsTrue((await scope.ServiceProvider.GetRequiredService<IBusinessService>().DeleteServiceAsync(new Actor(owner, false), business.Id, latte)).Succeeded);
        }

        foreach (var k in keys)
        {
            Assert.IsFalse(File.Exists(Path.Combine(App.StorageRoot, k)));
        }
    }

    [TestMethod]
    public async Task Review_photos_require_an_active_plan()
    {
        var owner = await App.CreateUserAsync(Samples.Email("rp-owner"));
        var business = await App.CreateBusinessAsync(owner);
        var visitor = await App.CreateUserAsync(Samples.Email("rp-visitor"));

        await using (var scope = App.Scope())
        {
            var reviews = scope.ServiceProvider.GetRequiredService<IReviewService>();
            var input = new ReviewInput { Rating = 5, Comment = "Muy buen café y atención rápida, volveré pronto." };
            var withPhoto = await reviews.SaveAsync(new Actor(visitor, false), business.Id, input, new ReviewPhotoChanges([Png()], []));
            Assert.IsFalse(withPhoto.Succeeded);
            Assert.Contains("reseñas con fotos", withPhoto.FirstError);
            Assert.IsTrue((await reviews.SaveAsync(new Actor(visitor, false), business.Id, input)).Succeeded); // sin fotos, sí
        }

        var browser = App.CreateBrowser();
        await Html.LoginAsync(browser, await App.WithDbAsync(db => db.Users.Where(u => u.Id == visitor).Select(u => u.Email).SingleAsync()));
        var page = await browser.GetStringAsync($"/negocios/{business.Slug}");
        Assert.DoesNotContain("name=\"photos\"", page);

        await App.ActivatePlanAsync(owner, business.Id);
        page = await browser.GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("name=\"photos\"", page);
        Assert.Contains("Opiniones y fotos", page);
    }

    [TestMethod]
    public async Task Gallery_layouts_unlock_with_each_plan()
    {
        var owner = await App.CreateUserAsync(Samples.Email("gl-owner"));
        var business = await App.CreateBusinessAsync(owner);
        await using (var scope = App.Scope())
        {
            Assert.IsTrue((await scope.ServiceProvider.GetRequiredService<IGalleryService>().UploadAsync(new Actor(owner, false), business.Id, ImageKind.Gallery, Png())).Succeeded);
        }

        Assert.IsTrue((await SetLayoutAsync(owner, business.Id, GalleryLayout.Grid)).Succeeded);
        Assert.IsFalse((await SetLayoutAsync(owner, business.Id, GalleryLayout.Mosaic)).Succeeded);

        await App.ActivatePlanAsync(owner, business.Id, "profesional");
        Assert.IsTrue((await SetLayoutAsync(owner, business.Id, GalleryLayout.Mosaic)).Succeeded);
        Assert.IsFalse((await SetLayoutAsync(owner, business.Id, GalleryLayout.Carousel)).Succeeded);
        Assert.Contains("class=\"gl-editorial", await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));

        await App.ActivatePlanAsync(owner, business.Id, "premium");
        Assert.IsTrue((await SetLayoutAsync(owner, business.Id, GalleryLayout.Spotlight)).Succeeded);
        Assert.Contains("data-gallery-spotlight", await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));
    }

    [TestMethod]
    public async Task Paid_plans_get_search_engine_visibility()
    {
        var owner = await App.CreateUserAsync(Samples.Email("seo-owner"));
        var business = await App.CreateBusinessAsync(owner);
        await AddServiceAsync(owner, business.Id, "Desayuno típico");

        var free = await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("<meta name=\"robots\" content=\"index,follow\" />", free);
        Assert.DoesNotContain("OfferCatalog", free);

        await App.ActivatePlanAsync(owner, business.Id);
        var paid = await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("max-image-preview:large", paid);
        Assert.Contains("OfferCatalog", paid);

        // Directo al servicio: el XML del sitemap se guarda en caché unos minutos y otras pruebas pudieron generarlo antes.
        await using var scope = App.Scope();
        var urls = await scope.ServiceProvider.GetRequiredService<ISeoService>().GetBusinessUrlsAsync(1);
        Assert.AreEqual(SeoService.PromotedPriority, urls.Single(u => u.Path.EndsWith(business.Slug, StringComparison.Ordinal)).Priority);
    }

    [TestMethod]
    public async Task Menu_categories_are_a_paid_benefit_and_group_the_public_menu()
    {
        var owner = await App.CreateUserAsync(Samples.Email("mc-owner"));
        var business = await App.CreateBusinessAsync(owner);
        var actor = new Actor(owner, false);
        await using var scope = App.Scope();
        var services = scope.ServiceProvider.GetRequiredService<IBusinessService>();
        var order = 0;
        async Task AddAsync(string name, string? group) =>
            Assert.IsTrue((await services.AddServiceAsync(actor, business.Id, new ServiceInput { Name = name, Description = group, PriceFrom = 5_000, SortOrder = order++ })).Succeeded);
        foreach (var (name, group) in new[] { ("Tinto 310 ml", "Bebidas"), ("Capuchino", "Bebidas"), ("Roll de canela", "Horneados"), ("Arepa con queso", "Horneados"), ("Torta de zanahoria", "Horneados") })
        {
            await AddAsync(name, group);
        }

        // Plan Gratis: sin categorías ni sugerencias.
        var free = await services.AddOfferingCategoryAsync(actor, business.Id, "Bebidas");
        Assert.IsFalse(free.Succeeded);
        Assert.IsEmpty((await services.GetServicesAsync(actor, business.Id)).Value!.SuggestedCategories);

        await App.ActivatePlanAsync(owner, business.Id, "profesional");
        await AddAsync("Galleta", "Postres");
        await AddAsync("Brownie", null);
        var dto = (await services.GetServicesAsync(actor, business.Id)).Value!;
        Assert.AreEqual(15, dto.MaxCategories);
        CollectionAssert.AreEqual(new[] { "Bebidas", "Horneados" }, dto.SuggestedCategories.ToArray()); // «Postres» aparece una sola vez

        var created = await services.CreateCategoriesFromDescriptionsAsync(actor, business.Id);
        Assert.IsTrue(created.Succeeded, created.FirstError);
        Assert.AreEqual(2, created.Value);
        dto = (await services.GetServicesAsync(actor, business.Id)).Value!;
        CollectionAssert.AreEqual(new[] { "Bebidas", "Horneados" }, dto.Categories.Select(c => c.Name).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 3 }, dto.Categories.Select(c => c.ServiceCount).ToArray());
        foreach (var s in dto.Services.Where(s => s.CategoryId is not null))
        {
            Assert.IsNull(s.Description);
        }

        // Nombres repetidos (sin importar tildes ni mayúsculas) no se aceptan.
        Assert.IsFalse((await services.AddOfferingCategoryAsync(actor, business.Id, "bebidas")).Succeeded);
        Assert.IsTrue((await services.AddOfferingCategoryAsync(actor, business.Id, "Postres")).Succeeded);
        dto = (await services.GetServicesAsync(actor, business.Id)).Value!;
        var postres = dto.Categories.Single(c => c.Name == "Postres").Id;
        var moved = await services.AssignOfferingsAsync(actor, business.Id, dto.Services.Where(s => s.Name is "Galleta" or "Brownie").Select(s => s.Id).ToList(), postres);
        Assert.AreEqual(2, moved.Value);

        // Postres sube al primer lugar.
        Assert.IsTrue((await services.MoveOfferingCategoryAsync(actor, business.Id, postres, -1)).Succeeded);
        Assert.IsTrue((await services.MoveOfferingCategoryAsync(actor, business.Id, postres, -1)).Succeeded);

        var page = await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}/menu");
        Assert.Contains("data-menu-section=\"cat-postres\"", page);
        Assert.IsTrue(page.IndexOf("cat-postres", StringComparison.Ordinal) < page.IndexOf("cat-bebidas", StringComparison.Ordinal));
        Assert.Contains("Ver los 7 productos y servicios", await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));

        // Al eliminar una categoría sus productos quedan sin categoría y se muestran en «Otros».
        Assert.IsTrue((await services.DeleteOfferingCategoryAsync(actor, business.Id, postres)).Succeeded);
        page = await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}/menu");
        Assert.Contains("data-menu-section=\"cat-otros\"", page);
        Assert.AreEqual(0, await App.WithDbAsync(db => db.OfferingCategories.CountAsync(c => c.Id == postres)));
    }
}
