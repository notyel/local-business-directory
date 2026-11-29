using System.Net;
using System.Net.Http.Headers;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Moderation;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>
/// Fotos de la experiencia en reseñas, opiniones destacadas, negocios cercanos, búsqueda avanzada con vista propia,
/// área de usuario con menú lateral y correos con la librería de Nayuba.
/// </summary>
[Collection(AppCollection.Name)]
public sealed class ReviewPhotosAndPagesTests(TestApp app)
{
    private const string GoodComment = "Excelente atención, productos frescos y precios justos. Volveré.";
    private const string LongComment = "Fuimos un sábado en la tarde: el lugar estaba limpio, la atención fue rápida y amable, " +
                                       "los precios son justos y la comida llegó caliente. Recomiendo reservar porque se llena.";

    private static ImageUpload Png() => new(new MemoryStream(BusinessTests.TinyPng), BusinessTests.TinyPng.Length, null);

    private async Task<Result> ReviewAsync(Guid userId, Guid businessId, int rating, string comment = GoodComment, int photos = 0, IReadOnlyCollection<Guid>? remove = null)
    {
        await using var scope = app.Scope();
        return await scope.ServiceProvider.GetRequiredService<IReviewService>().SaveAsync(new Actor(userId, false), businessId,
            new ReviewInput { Rating = rating, Comment = comment },
            new ReviewPhotoChanges(Enumerable.Range(0, photos).Select(_ => Png()).ToList(), remove ?? []));
    }

    private Task<List<string>> PhotoKeysAsync(Guid businessId) =>
        app.WithDbAsync(db => db.ReviewPhotos.Where(p => p.BusinessId == businessId).Select(p => p.StorageKey).ToListAsync());

    [Fact]
    public async Task Reviews_accept_up_to_four_validated_photos_that_are_stored_and_cleaned_up()
    {
        var ownerEmail = Samples.Email("ph-owner");
        var owner = await app.CreateUserAsync(ownerEmail);
        var business = await app.CreateBusinessAsync(owner);
        await app.ActivatePlanAsync(owner, business.Id); // las reseñas con fotos son un beneficio de pago
        var visitor = await app.CreateUserAsync(Samples.Email("ph-visitor"));

        var tooMany = await ReviewAsync(visitor, business.Id, 5, photos: 5);
        Assert.False(tooMany.Succeeded);
        Assert.Contains("hasta 4 fotos", tooMany.FirstError);

        await using (var scope = app.Scope())
        {
            var fake = new ImageUpload(new MemoryStream("<svg onload=alert(1)>"u8.ToArray()), 21, null);
            var invalid = await scope.ServiceProvider.GetRequiredService<IReviewService>().SaveAsync(new Actor(visitor, false), business.Id,
                new ReviewInput { Rating = 5, Comment = GoodComment }, new ReviewPhotoChanges([fake], []));
            Assert.False(invalid.Succeeded);
            Assert.Contains("Formato de foto no permitido", invalid.FirstError);
        }

        Assert.Empty(await PhotoKeysAsync(business.Id));
        Assert.Equal(0, await app.WithDbAsync(db => db.Reviews.CountAsync(r => r.BusinessId == business.Id)));

        Assert.True((await ReviewAsync(visitor, business.Id, 5, photos: 3)).Succeeded);
        var keys = await PhotoKeysAsync(business.Id);
        Assert.Equal(3, keys.Count);
        Assert.All(keys, k => Assert.True(File.Exists(Path.Combine(app.StorageRoot, k))));

        // Editar: quitar una y agregar dos (3 - 1 + 2 = 4, el máximo).
        var (toRemove, removedKey) = await app.WithDbAsync(db => db.ReviewPhotos.Where(p => p.BusinessId == business.Id).OrderBy(p => p.SortOrder)
            .Select(p => new ValueTuple<Guid, string>(p.Id, p.StorageKey)).FirstAsync());
        Assert.False((await ReviewAsync(visitor, business.Id, 4, photos: 2)).Succeeded); // 3 + 2 > 4
        Assert.True((await ReviewAsync(visitor, business.Id, 4, photos: 2, remove: [toRemove])).Succeeded);
        var edited = await PhotoKeysAsync(business.Id);
        Assert.Equal(4, edited.Count);
        Assert.False(File.Exists(Path.Combine(app.StorageRoot, removedKey)));
        Assert.DoesNotContain(removedKey, edited);

        // El aviso al propietario menciona las fotos.
        var ownerMail = await app.WithDbAsync(db => db.EmailMessages.SingleAsync(m => m.ToAddress == ownerEmail && m.Subject.StartsWith("Nueva reseña")));
        Assert.Contains("foto(s)", ownerMail.HtmlBody);

        // Eliminar la reseña borra sus fotos del almacenamiento.
        await using (var scope = app.Scope())
        {
            var reviewId = await app.WithDbAsync(db => db.Reviews.Where(r => r.BusinessId == business.Id).Select(r => r.Id).SingleAsync());
            Assert.True((await scope.ServiceProvider.GetRequiredService<IReviewService>().DeleteAsync(new Actor(visitor, false), reviewId)).Succeeded);
        }

        Assert.Empty(await PhotoKeysAsync(business.Id));
        Assert.All(edited, k => Assert.False(File.Exists(Path.Combine(app.StorageRoot, k))));
    }

    [Fact]
    public async Task Business_page_highlights_ratings_customer_photos_and_best_reviews()
    {
        var owner = await app.CreateUserAsync(Samples.Email("hl-owner"));
        var business = await app.CreateBusinessAsync(owner);
        await app.ActivatePlanAsync(owner, business.Id);
        var users = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => app.CreateUserAsync(Samples.Email("hl"), name: "Cliente Feliz")));

        Assert.True((await ReviewAsync(users[0], business.Id, 5, LongComment, photos: 2)).Succeeded);
        Assert.True((await ReviewAsync(users[1], business.Id, 4)).Succeeded);
        Assert.True((await ReviewAsync(users[2], business.Id, 2, "La comida llegó fría y tuvimos que esperar casi una hora para pagar.", photos: 1)).Succeeded);
        Assert.True((await ReviewAsync(users[3], business.Id, 5)).Succeeded);

        var html = await app.CreateBrowser().GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("Opiniones y fotos", html);
        Assert.Contains("Fotos de clientes <span class=\"font-normal text-gris-500\">(3)</span>", html);
        Assert.Contains("75 % lo recomienda", html);
        Assert.Contains("Opiniones destacadas", html);
        Assert.Contains("La opinión positiva más útil", html);
        Assert.Contains("La opinión crítica más útil", html);
        Assert.Contains("Con fotos (2)", html);
        Assert.Contains("data-photo-viewer=\"clientes\"", html);

        // Filtro "con fotos": solo las dos reseñas que tienen fotos.
        await using (var scope = app.Scope())
        {
            var page = await scope.ServiceProvider.GetRequiredService<IReviewService>().GetPageAsync(business.Id, ReviewSort.WithPhotos, 1);
            Assert.Equal(2, page.Reviews.TotalCount);
            Assert.All(page.Reviews.Items, r => Assert.NotEmpty(r.Photos));
            Assert.Equal(ReviewHighlightKind.Positive, page.Highlights[0].Kind);
            Assert.Equal(5, page.Highlights[0].Review.Rating);
            Assert.NotEmpty(page.Highlights[0].Review.Photos); // con fotos primero
            Assert.Equal(2, page.Highlights[1].Review.Rating);
        }

        // Una reseña oculta por moderación deja de aportar fotos.
        var adminId = await app.EnsureAdminAsync();
        var critical = await app.WithDbAsync(db => db.Reviews.Where(r => r.BusinessId == business.Id && r.Rating == 2).Select(r => r.Id).SingleAsync());
        await using (var scope = app.Scope())
        {
            Assert.True((await scope.ServiceProvider.GetRequiredService<IModerationService>().SetReviewHiddenAsync(new Actor(adminId, true), critical, true, "Prueba")).Succeeded);
            var page = await scope.ServiceProvider.GetRequiredService<IReviewService>().GetPageAsync(business.Id, ReviewSort.Newest, 1);
            Assert.Equal(2, page.TotalCustomerPhotos);
            Assert.DoesNotContain(page.Highlights, h => h.Review.Id == critical);
        }
    }

    [Fact]
    public async Task Review_with_photo_can_be_posted_from_the_public_form()
    {
        var owner = await app.CreateUserAsync(Samples.Email("form-owner"));
        var business = await app.CreateBusinessAsync(owner);
        await app.ActivatePlanAsync(owner, business.Id);
        var email = Samples.Email("form-visitor");
        await app.CreateUserAsync(email);
        var browser = app.CreateBrowser();
        await Html.LoginAsync(browser, email);

        var page = await browser.GetStringAsync($"/negocios/{business.Slug}");
        Assert.Contains("enctype=\"multipart/form-data\"", page);
        Assert.Contains("name=\"photos\"", page);

        var token = await Html.GetTokenAsync(browser, $"/negocios/{business.Slug}");
        using var content = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent(business.Slug), "slug" },
            { new StringContent("4"), "ReviewForm.Rating" },
            { new StringContent(GoodComment), "ReviewForm.Comment" }
        };
        var file = new ByteArrayContent(BusinessTests.TinyPng);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "photos", "visita.png");
        var response = await browser.PostAsync($"/negocios/{business.Id}/resena", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Assert.Single(await PhotoKeysAsync(business.Id));
        var mine = await browser.GetStringAsync("/perfil/resenas");
        Assert.Contains("review-thumb", mine);
    }

    [Fact]
    public async Task Business_profile_lists_nearby_businesses_with_a_map_link()
    {
        var owner = await app.CreateUserAsync(Samples.Email("near-owner"));
        // Un punto propio (dentro de Cartagena, lejos del de los demás tests): la lista de cercanos tiene un límite y
        // los negocios de otras pruebas en las coordenadas por defecto podían dejar fuera al vecino.
        var lat = 10.39 + Random.Shared.NextDouble() / 100;
        var lng = -75.50 + Random.Shared.NextDouble() / 100;
        var main = await app.CreateBusinessAsync(owner, b => { b.Latitude = lat; b.Longitude = lng; });
        var neighborName = Samples.UniqueName("Ferretería Vecina");
        await app.CreateBusinessAsync(owner, b => { b.Name = neighborName; b.Phone = null; b.Latitude = lat + 0.0003; b.Longitude = lng + 0.0003; });

        var html = await app.CreateBrowser().GetStringAsync($"/negocios/{main.Slug}");
        Assert.Contains("Negocios cerca de", html);
        Assert.Contains(neighborName, html);
        Assert.Contains("orden=Distance", html);
        Assert.Contains("vista=mapa", html);
    }

    [Fact]
    public async Task Advanced_search_has_its_own_view_prefilled_from_the_query()
    {
        var client = app.CreateBrowser();
        var html = await client.GetStringAsync("/buscar/avanzada?q=museo&tipo=lugar&municipio=13001&calificacion=4&abierto=true");
        Assert.Contains("<h1 class=\"font-display text-[26px] leading-tight font-extrabold sm:text-3xl lg:text-4xl\">Búsqueda avanzada</h1>", html);
        Assert.Contains("action=\"/buscar\"", html);
        Assert.Contains("value=\"museo\"", html);
        Assert.Contains("value=\"lugar\" class=\"sr-only\" checked=\"checked\"", html);
        Assert.Contains("<option value=\"13\" selected=\"selected\">", html);
        Assert.Contains("<option value=\"13001\" selected=\"selected\">", html);
        Assert.Contains("name=\"abierto\" value=\"true\" checked=\"checked\"", html);
        Assert.Contains("noindex,follow", html);
        Assert.DoesNotContain("id=\"results\"", html); // no es la página de resultados

        var results = await client.GetStringAsync("/buscar?q=museo");
        Assert.Contains("href=\"/buscar/avanzada?q=museo\"", results);
        Assert.Contains("href=\"/buscar/avanzada\"", await client.GetStringAsync("/"));
    }

    [Fact]
    public async Task Account_pages_share_a_left_menu_with_the_current_section_marked()
    {
        var email = Samples.Email("menu");
        await app.CreateUserAsync(email, name: "Persona Menú");
        var browser = app.CreateBrowser();
        await Html.LoginAsync(browser, email);

        foreach (var (url, heading) in new[] { ("/perfil", "Datos personales"), ("/perfil/seguridad", "Seguridad y sesiones"), ("/perfil/resenas", "Mis reseñas y fotos"),
                     ("/favoritos", "Favoritos"), ("/mis-pagos", "Pagos y facturación"), ("/mis-negocios", "Mis negocios"), ("/perfil/eliminar", "Eliminar cuenta") })
        {
            var html = await browser.GetStringAsync(url);
            Assert.Contains("class=\"account-sidebar\"", html);
            Assert.Contains($"<a href=\"{url}\" class=\"account-nav-link", html);
            Assert.Matches($"href=\"{url}\" class=\"account-nav-link[^\"]*\" aria-current=\"page\"", html);
            Assert.Contains($">{heading}</h1>", html);
            Assert.Contains("Persona Menú", html);
        }
    }

    [Fact]
    public async Task Outbox_emails_use_the_nayuba_template_and_branding()
    {
        var email = Samples.Email("brand");
        await app.CreateUserAsync(email, verified: false, name: "Ana <b>Negrita</b>");
        var message = await app.WithDbAsync(db => db.EmailMessages.Where(m => m.ToAddress == email).SingleAsync());
        Assert.Equal("Confirma tu correo en Nayuba", message.Subject);
        Assert.Contains("#FFC400", message.HtmlBody);
        Assert.Contains("#17191D", message.HtmlBody);
        Assert.Contains("Hola Ana &lt;b&gt;Negrita&lt;/b&gt;,", message.HtmlBody);
        Assert.Contains("https://localhost/cuenta/verificar-correo?token=", message.HtmlBody);
        Assert.Contains("https://localhost/privacidad", message.HtmlBody);
        Assert.Contains("Confirmar mi correo: https://localhost/cuenta/verificar-correo?token=", message.TextBody);
        Assert.DoesNotContain("{{", message.HtmlBody);
    }

    [Fact]
    public async Task Home_recommends_local_places_for_the_visitor_city()
    {
        var owner = await app.CreateUserAsync(Samples.Email("local-owner"));
        await app.CreateBusinessAsync(owner);

        var partial = await app.CreateBrowser().GetAsync("/inicio/cerca?municipio=13001");
        Assert.Equal(HttpStatusCode.OK, partial.StatusCode);
        var html = await partial.Content.ReadAsStringAsync();
        Assert.Contains("Lo mejor de Cartagena de Indias", html);
        Assert.Contains("role=\"tablist\"", html);
        Assert.Equal(HttpStatusCode.NoContent, (await app.CreateBrowser().GetAsync("/inicio/cerca?municipio=99999")).StatusCode);

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Cookie", "nayuba_ubicacion=13001");
        var home = await (await app.CreateBrowser().SendAsync(request)).Content.ReadAsStringAsync();
        Assert.Contains("Recomendados para ti", home);
        Assert.Contains("data-local-picks", await app.CreateBrowser().GetStringAsync("/"));
    }

    [Fact]
    public async Task Legal_pages_cover_colombian_data_protection_and_consumer_rules()
    {
        var client = app.CreateBrowser();
        var terms = await client.GetStringAsync("/terminos");
        Assert.Contains("derecho de retracto", terms);
        Assert.Contains("Ley 1480 de 2011", terms);
        Assert.Contains("Peticiones, quejas y reclamos", terms);
        var privacy = await client.GetStringAsync("/privacidad");
        Assert.Contains("Ley Estatutaria 1581 de 2012", privacy);
        Assert.Contains("diez (10) días hábiles", privacy);
        Assert.Contains("nayuba_ubicacion", privacy);
        Assert.Contains("class=\"legal-toc\"", privacy);
    }

    [Fact]
    public async Task Profile_invites_the_user_to_a_paid_plan_with_real_prices()
    {
        var email = Samples.Email("plans");
        await app.CreateUserAsync(email);
        var browser = app.CreateBrowser();
        await Html.LoginAsync(browser, email);
        var html = await browser.GetStringAsync("/perfil");
        Assert.Contains("Más clientes te encuentran con un plan", html);
        Assert.Contains("Recomendado", html);
        Assert.Contains("/mes", html);
    }
}
