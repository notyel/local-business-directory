using System.Net;
using System.Net.Http.Headers;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Catalog;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>US-009 a US-013: categorías, registro, gestión, galería y ficha pública.</summary>
[TestClass]
public sealed class BusinessTests : AppTestBase<TestApp>
{
    private static Dictionary<string, string> Form(BusinessInput input)
    {
        var fields = new Dictionary<string, string>
        {
            ["Input.Name"] = input.Name,
            ["Input.ShortDescription"] = input.ShortDescription,
            ["Input.Description"] = input.Description ?? string.Empty,
            ["Input.PrimaryCategoryId"] = input.PrimaryCategoryId?.ToString() ?? string.Empty,
            ["Input.DepartmentCode"] = input.DepartmentCode ?? string.Empty,
            ["Input.MunicipalityCode"] = input.MunicipalityCode ?? string.Empty,
            ["Input.Address"] = input.Address,
            ["Input.Neighborhood"] = input.Neighborhood ?? string.Empty,
            ["Input.Latitude"] = input.Latitude?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            ["Input.Longitude"] = input.Longitude?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            ["Input.Phone"] = input.Phone ?? string.Empty,
            ["Input.WhatsApp"] = input.WhatsApp ?? string.Empty,
            ["Input.Email"] = input.Email ?? string.Empty
        };
        return fields;
    }

    [TestMethod]
    public async Task Category_service_rejects_duplicate_slug_and_hides_inactive_categories()
    {
        var adminId = await App.EnsureAdminAsync();
        await using var scope = App.Scope();
        var service = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var actor = new Actor(adminId, true);
        var name = Samples.UniqueName("Categoría QA");
        var created = await service.CreateAsync(actor, new CategoryInput { Name = name, Icon = "store" });
        Assert.IsTrue(created.Succeeded, created.FirstError);
        var duplicate = await service.CreateAsync(actor, new CategoryInput { Name = name + " bis", Slug = LocalBusinessDirectory.Domain.Common.TextUtils.Slugify(name), Icon = "store" });
        Assert.IsFalse(duplicate.Succeeded);

        var nested = await service.CreateAsync(actor, new CategoryInput { Name = "Hija", ParentId = await App.CategoryIdAsync("restaurantes"), Icon = "store" });
        Assert.IsFalse(nested.Succeeded); // "restaurantes" es subcategoría: no admite hijos.

        Assert.IsTrue((await service.UpdateAsync(actor, created.Value, new CategoryInput { Name = name, Icon = "store", IsActive = false })).Succeeded);
        Assert.IsNull(await service.GetActiveByIdAsync(created.Value));
        var html = await App.CreateBrowser().GetStringAsync("/categorias");
        Assert.DoesNotContain(name, html);
        Assert.Contains("Restaurantes y comida", html);
    }

    [TestMethod]
    public async Task Category_with_published_businesses_cannot_be_deactivated()
    {
        var adminId = await App.EnsureAdminAsync();
        var ownerId = await App.CreateUserAsync(Samples.Email("cat-owner"));
        var categoryId = await App.CategoryIdAsync("ferreterias");
        await App.CreateBusinessAsync(ownerId, b => b.PrimaryCategoryId = categoryId);
        await using var scope = App.Scope();
        var service = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var input = (await service.GetForEditAsync(categoryId))!;
        input.IsActive = false;
        var result = await service.UpdateAsync(new Actor(adminId, true), categoryId, input);
        Assert.IsFalse(result.Succeeded);
        Assert.Contains("negocio(s) publicados", result.FirstError);
    }

    [TestMethod]
    public async Task Unverified_user_is_redirected_when_registering_a_business()
    {
        var email = Samples.Email("unverified");
        await App.CreateUserAsync(email, verified: false);
        var client = App.CreateBrowser();
        await Html.LoginAsync(client, email);
        var response = await client.GetAsync("/mis-negocios/registrar");
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);
        Assert.EndsWith("/mis-negocios", response.Headers.Location!.ToString());
    }

    [TestMethod]
    public async Task Registering_through_the_form_publishes_and_redirects_to_management()
    {
        var email = Samples.Email("form");
        await App.CreateUserAsync(email);
        var client = App.CreateBrowser();
        await Html.LoginAsync(client, email);
        var input = Samples.Business();
        input.PrimaryCategoryId = await App.CategoryIdAsync("cafeterias-y-panaderias");
        input.WhatsApp = "300 " + Random.Shared.Next(100, 999) + " " + Random.Shared.Next(1000, 9999);
        var response = await Html.PostFormAsync(client, "/mis-negocios/registrar", "/mis-negocios/registrar", Form(input));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);

        var business = await App.WithDbAsync(db => db.Businesses.SingleAsync(b => b.Name == input.Name));
        Assert.AreEqual(BusinessStatus.Published, business.Status);
        Assert.StartsWith("+57300", business.WhatsApp);
        Assert.StartsWith(TextSlug(input.Name), business.Slug);
        Assert.EndsWith("cartagena-de-indias", business.Slug);
        Assert.AreEqual(HttpStatusCode.OK, (await App.CreateBrowser().GetAsync($"/negocios/{business.Slug}")).StatusCode);
    }

    [TestMethod]
    public async Task Form_validation_rejects_location_far_from_selected_municipality_and_missing_contact()
    {
        var email = Samples.Email("faraway");
        await App.CreateUserAsync(email);
        var client = App.CreateBrowser();
        await Html.LoginAsync(client, email);
        var input = Samples.Business();
        input.PrimaryCategoryId = await App.CategoryIdAsync("restaurantes");
        input.Latitude = 6.2442; // Medellín
        input.Longitude = -75.5812;
        input.Email = null;
        var response = await Html.PostFormAsync(client, "/mis-negocios/registrar", "/mis-negocios/registrar", Form(input));
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("más de 60 km de Cartagena de Indias", html);
        Assert.Contains("al menos un medio de contacto", html);
    }

    [TestMethod]
    public async Task Same_name_in_same_municipality_gets_distinct_slugs_and_duplicates_go_to_review()
    {
        var ownerId = await App.CreateUserAsync(Samples.Email("dupes"));
        var name = Samples.UniqueName("Panadería Gemela");
        var first = await App.CreateBusinessAsync(ownerId, b => { b.Name = name; b.Latitude = 10.4000; b.Longitude = -75.5000; });
        var second = await App.CreateBusinessAsync(ownerId, b => { b.Name = name; b.Latitude = 10.4005; b.Longitude = -75.5003; });
        var third = await App.CreateBusinessAsync(ownerId, b => { b.Name = name; b.Latitude = 10.4600; b.Longitude = -75.5100; });

        Assert.AreNotEqual(first.Slug, second.Slug);
        Assert.AreEqual(BusinessStatus.Published, first.Status);
        Assert.AreEqual(BusinessStatus.UnderReview, second.Status); // a menos de 150 m
        Assert.AreEqual(BusinessStatus.Published, third.Status);   // lejos: no es duplicado

        Assert.AreEqual(HttpStatusCode.NotFound, (await App.CreateBrowser().GetAsync($"/negocios/{second.Slug}")).StatusCode);
    }

    [TestMethod]
    public async Task Same_phone_is_detected_as_possible_duplicate()
    {
        var ownerId = await App.CreateUserAsync(Samples.Email("phone"));
        var phone = $"605{Random.Shared.Next(1000000, 9999999)}";
        await App.CreateBusinessAsync(ownerId, b => b.Phone = phone);
        var other = await App.CreateBusinessAsync(ownerId, b => { b.Phone = phone; b.Latitude = 10.45; b.Longitude = -75.52; });
        Assert.AreEqual(BusinessStatus.UnderReview, other.Status);
    }

    [TestMethod]
    public async Task Non_owner_gets_404_on_management_pages_and_owner_can_unpublish()
    {
        var ownerEmail = Samples.Email("owner");
        var ownerId = await App.CreateUserAsync(ownerEmail);
        var business = await App.CreateBusinessAsync(ownerId);
        var stranger = App.CreateBrowser();
        await Html.LoginAsync(stranger, (await CreateOther()).Email);
        foreach (var page in new[] { "", "/editar", "/horarios", "/servicios", "/galeria", "/estadisticas", "/plan" })
        {
            Assert.AreEqual(HttpStatusCode.NotFound, (await stranger.GetAsync($"/mis-negocios/{business.Id}{page}")).StatusCode);
        }

        var owner = App.CreateBrowser();
        await Html.LoginAsync(owner, ownerEmail);
        foreach (var page in new[] { "", "/editar", "/horarios", "/servicios", "/galeria", "/estadisticas", "/plan" })
        {
            Assert.AreEqual(HttpStatusCode.OK, (await owner.GetAsync($"/mis-negocios/{business.Id}{page}")).StatusCode);
        }

        var unpublish = await Html.PostFormAsync(owner, $"/mis-negocios/{business.Id}", $"/mis-negocios/{business.Id}/visibilidad", new Dictionary<string, string> { ["publish"] = "false" });
        Assert.AreEqual(HttpStatusCode.Redirect, unpublish.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await App.CreateBrowser().GetAsync($"/negocios/{business.Slug}")).StatusCode);
        var ownerView = await owner.GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("no es visible para el público", ownerView);
    }

    [TestMethod]
    public async Task Renaming_business_redirects_old_slug_with_301()
    {
        var ownerId = await App.CreateUserAsync(Samples.Email("rename"));
        var business = await App.CreateBusinessAsync(ownerId);
        await using var scope = App.Scope();
        var service = scope.ServiceProvider.GetRequiredService<IBusinessService>();
        var actor = new Actor(ownerId, false);
        var edit = (await service.GetForEditAsync(actor, business.Id)).Value!;
        var originalName = edit.Input.Name;
        edit.Input.Name = Samples.UniqueName("Nuevo Nombre");
        var updated = await service.UpdateAsync(actor, business.Id, edit.Input);
        Assert.IsTrue(updated.Succeeded, updated.FirstError);
        Assert.AreNotEqual(business.Slug, updated.Value);

        var response = await App.CreateBrowser().GetAsync($"/negocios/{business.Slug}");
        Assert.AreEqual(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.AreEqual($"/negocios/{updated.Value}", response.Headers.Location!.OriginalString);

        // Volver al nombre original recupera el slug sin conflictos y el nuevo slug pasa al historial.
        edit.Input.Name = originalName;
        var restored = await service.UpdateAsync(actor, business.Id, edit.Input);
        Assert.IsTrue(restored.Succeeded, restored.FirstError);
        Assert.AreEqual(business.Slug, restored.Value);
        Assert.AreEqual(HttpStatusCode.OK, (await App.CreateBrowser().GetAsync($"/negocios/{business.Slug}")).StatusCode);
        Assert.AreEqual(HttpStatusCode.MovedPermanently, (await App.CreateBrowser().GetAsync($"/negocios/{updated.Value}")).StatusCode);
    }

    [TestMethod]
    public async Task Weekly_hours_validation_and_open_state_in_colombia_time()
    {
        var ownerId = await App.CreateUserAsync(Samples.Email("hours"));
        var business = await App.CreateBusinessAsync(ownerId);
        await using var scope = App.Scope();
        var service = scope.ServiceProvider.GetRequiredService<IBusinessService>();
        var actor = new Actor(ownerId, false);

        var overlapping = await service.SaveWeeklyHoursAsync(actor, business.Id,
        [
            new HourIntervalInput { Day = DayOfWeek.Monday, OpensAt = new TimeOnly(8, 0), ClosesAt = new TimeOnly(12, 0) },
            new HourIntervalInput { Day = DayOfWeek.Monday, OpensAt = new TimeOnly(11, 0), ClosesAt = new TimeOnly(15, 0) }
        ]);
        Assert.IsFalse(overlapping.Succeeded);
        Assert.Contains("solaparse", overlapping.FirstError);

        var intervals = Enum.GetValues<DayOfWeek>().Select(d => new HourIntervalInput { Day = d, OpensAt = new TimeOnly(8, 0), ClosesAt = new TimeOnly(18, 0) }).ToList();
        Assert.IsTrue((await service.SaveWeeklyHoursAsync(actor, business.Id, intervals)).Succeeded);

        // 10:00 en Bogotá (15:00 UTC) → abierto; 20:00 en Bogotá (01:00 UTC del día siguiente) → cerrado.
        var today = DateTime.UtcNow.Date;
        try
        {
            App.Clock.Fixed = today.AddHours(15);
            Assert.Contains("Abierto ahora", await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));
            App.Clock.Fixed = today.AddDays(1).AddHours(1);
            var closed = MainContent(await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));
            Assert.DoesNotContain("Abierto ahora", closed);
            Assert.Contains(">Cerrado<", closed);

            // Excepción: el día está cerrado aunque el horario semanal diga lo contrario.
            App.Clock.Fixed = today.AddHours(15);
            var localDate = LocalBusinessDirectory.Domain.Common.ColombiaTime.DateOf(today.AddHours(15));
            var exception = await service.AddExceptionAsync(actor, business.Id, new HourExceptionInput { Date = localDate, IsClosed = true, Note = "Festivo" });
            Assert.IsTrue(exception.Succeeded, exception.FirstError);
            var holiday = MainContent(await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}"));
            Assert.DoesNotContain("Abierto ahora", holiday);
            Assert.Contains("Horarios especiales", holiday);
        }
        finally
        {
            App.Clock.Fixed = null;
        }
    }

    [TestMethod]
    public async Task Services_respect_the_plan_limit()
    {
        var ownerId = await App.CreateUserAsync(Samples.Email("services"));
        var business = await App.CreateBusinessAsync(ownerId);
        await using var scope = App.Scope();
        var service = scope.ServiceProvider.GetRequiredService<IBusinessService>();
        var actor = new Actor(ownerId, false);
        for (var i = 0; i < 5; i++)
        {
            Assert.IsTrue((await service.AddServiceAsync(actor, business.Id, new ServiceInput { Name = $"Servicio {i}", PriceFrom = 10000 })).Succeeded);
        }

        var sixth = await service.AddServiceAsync(actor, business.Id, new ServiceInput { Name = "Servicio extra" });
        Assert.IsFalse(sixth.Succeeded);
        Assert.Contains("Gratis permite hasta 5 servicios", sixth.FirstError);

        var keywords = await App.WithDbAsync(db => db.Businesses.Where(b => b.Id == business.Id).Select(b => b.SearchKeywords).SingleAsync());
        Assert.Contains("Servicio 4", keywords);
    }

    [TestMethod]
    public async Task Gallery_validates_signature_size_and_plan_limit_and_shows_images()
    {
        var ownerEmail = Samples.Email("gallery");
        var ownerId = await App.CreateUserAsync(ownerEmail);
        var business = await App.CreateBusinessAsync(ownerId);
        var client = App.CreateBrowser();
        await Html.LoginAsync(client, ownerEmail);

        var fake = await UploadAsync(client, business.Id, "Gallery", "fake.jpg", "esto no es una imagen"u8.ToArray());
        Assert.AreEqual(HttpStatusCode.Redirect, fake.StatusCode);
        Assert.AreEqual(0, await App.WithDbAsync(db => db.BusinessImages.CountAsync(i => i.BusinessId == business.Id)));

        Assert.AreEqual(HttpStatusCode.Redirect, (await UploadAsync(client, business.Id, "Logo", "logo.png", TinyPng)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Redirect, (await UploadAsync(client, business.Id, "Cover", "cover.png", TinyPng)).StatusCode);
        for (var i = 0; i < 6; i++)
        {
            await UploadAsync(client, business.Id, "Gallery", $"foto{i}.png", TinyPng);
        }

        var images = await App.WithDbAsync(db => db.BusinessImages.Where(i => i.BusinessId == business.Id).ToListAsync());
        Assert.AreEqual(5, images.Count(i => i.Kind == ImageKind.Gallery));
        Assert.ContainsSingle(i => i.Kind == ImageKind.Logo, images);
        foreach (var i in images)
        {
            Assert.IsTrue(File.Exists(Path.Combine(App.StorageRoot, i.StorageKey.Replace('/', Path.DirectorySeparatorChar))));
        }

        var page = await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("loading=\"lazy\"", page);
        var logo = images.Single(i => i.Kind == ImageKind.Logo);
        var media = await App.CreateBrowser().GetAsync($"/media/{logo.StorageKey}");
        Assert.AreEqual(HttpStatusCode.OK, media.StatusCode);
        Assert.AreEqual("image/png", media.Content.Headers.ContentType!.MediaType);

        // Reemplazar el logo elimina el archivo anterior.
        await UploadAsync(client, business.Id, "Logo", "logo2.png", TinyPng);
        Assert.IsFalse(File.Exists(Path.Combine(App.StorageRoot, logo.StorageKey.Replace('/', Path.DirectorySeparatorChar))));
    }

    [TestMethod]
    public async Task Public_page_has_json_ld_contact_links_and_suspended_returns_404()
    {
        var ownerId = await App.CreateUserAsync(Samples.Email("public"));
        var business = await App.CreateBusinessAsync(ownerId, b => { b.WhatsApp = $"31{Random.Shared.Next(10000000, 99999999)}"; b.Phone = $"605{Random.Shared.Next(1000000, 9999999)}"; });
        var html = await App.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        // Tipo schema.org específico de la categoría (restaurantes → Restaurant), sin propiedades nulas.
        Assert.Contains("\"@type\":\"Restaurant\"", html);
        Assert.Contains("type=\"application/ld+json\"", html);
        Assert.DoesNotContain(":null", html);
        Assert.Contains("https://wa.me/573", html);
        Assert.Contains("href=\"tel:", html);
        Assert.Contains("data-track=\"PhoneClick\"", html);
        Assert.Contains("mailto:contacto@negocio.test", html);
        Assert.Contains($"<link rel=\"canonical\" href=\"https://localhost/negocios/{business.Slug}\"", html);
        Assert.AreEqual(1, html.Split("rel=\"canonical\"").Length - 1);

        await App.WithDbAsync(async db =>
        {
            var entity = await db.Businesses.SingleAsync(b => b.Id == business.Id);
            entity.Status = BusinessStatus.Suspended;
            await db.SaveChangesAsync();
        });
        Assert.AreEqual(HttpStatusCode.NotFound, (await App.CreateBrowser().GetAsync($"/negocios/{business.Slug}")).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await App.CreateBrowser().GetAsync("/negocios/no-existe-este-negocio")).StatusCode);
    }

    /// <summary>La ficha sin la sección "Cerca" (las tarjetas de negocios vecinos muestran su propio estado de horario).</summary>
    private static string MainContent(string html) => html.IndexOf("id=\"cerca\"", StringComparison.Ordinal) is var i and >= 0 ? html[..i] : html;

    internal static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, Guid businessId, string kind, string fileName, byte[] bytes)
    {
        var token = await Html.GetTokenAsync(client, $"/mis-negocios/{businessId}/galeria");
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(token), "__RequestVerificationToken");
        content.Add(new StringContent(kind), "kind");
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "file", fileName);
        return await client.PostAsync($"/mis-negocios/{businessId}/galeria", content);
    }

    private async Task<(Guid Id, string Email)> CreateOther()
    {
        var email = Samples.Email("other");
        return (await App.CreateUserAsync(email), email);
    }

    private static string TextSlug(string name) => LocalBusinessDirectory.Domain.Common.TextUtils.Slugify(name);
}
