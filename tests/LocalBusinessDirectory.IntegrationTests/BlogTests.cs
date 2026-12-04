using System.Net;
using LocalBusinessDirectory.Application.Content;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Infrastructure.Blog;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>Aplicación con una carpeta de blog propia y vacía; las pruebas indexan a mano (sin vigilante).</summary>
public sealed class BlogApp() : TestApp(new Dictionary<string, string?>
{
    ["Blog:ContentPath"] = ContentFolder,
    ["Blog:IndexOnStartup"] = "false",
    ["Blog:WatchForChanges"] = "false",
    ["Blog:ShowScheduled"] = "false"
})
{
    // Estático para poder pasarlo al constructor base; cada ejecución usa una carpeta nueva.
    private static readonly string ContentFolder = Path.Combine(Path.GetTempPath(), "lbd-tests", $"blog-{Guid.NewGuid():N}");

    public string ContentRoot => ContentFolder;

    public void WritePost(string relativePath, string content)
    {
        var path = Path.Combine(ContentFolder, "posts", relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    public void DeletePost(string relativePath) => File.Delete(Path.Combine(ContentFolder, "posts", relativePath));

    public void WriteAuthor(string slug, string content)
    {
        Directory.CreateDirectory(Path.Combine(ContentFolder, "authors"));
        File.WriteAllText(Path.Combine(ContentFolder, "authors", $"{slug}.md"), content);
    }

    public async Task<BlogIndexReport> SyncAsync(bool force = false)
    {
        await using var scope = Scope();
        return await scope.ServiceProvider.GetRequiredService<IBlogIndexer>().SyncAsync(force);
    }

    public static string Post(string title, string date, string body, string? category = null, string? tags = null, string? author = null, string? extra = null) =>
        $"""
        ---
        title: "{title}"
        description: "Descripción de {title}."
        date: {date}
        {(category is null ? "" : $"category: \"{category}\"")}
        {(tags is null ? "" : $"tags: \"{tags}\"")}
        {(author is null ? "" : $"author: \"{author}\"")}
        {extra}
        ---

        {body}
        """;
}

[TestClass]
public sealed class BlogTests : AppTestBase<BlogApp>
{
    private static readonly DateTime Noon = new(2026, 11, 29, 17, 0, 0, DateTimeKind.Utc); // 12:00 en Colombia

    [TestMethod]
    public async Task Sync_only_reprocesses_changed_files_and_removes_deleted_ones()
    {
        App.Clock.Fixed = Noon;
        App.WritePost("2026/11-01-indexado-uno.md", BlogApp.Post("Indexado uno", "2026-11-01", "Texto uno.", "Pruebas de índice", "alfa, beta"));
        App.WritePost("2026/11-02-indexado-dos.md", BlogApp.Post("Indexado dos", "2026-11-02", "Texto dos.", "Pruebas de índice", "beta"));

        var first = await App.SyncAsync();
        Assert.IsEmpty(first.Errors);
        Assert.IsTrue(first.Added >= 2);

        var second = await App.SyncAsync();
        Assert.AreEqual(0, second.Added + second.Updated + second.Removed);

        App.WritePost("2026/11-01-indexado-uno.md", BlogApp.Post("Indexado uno (editado)", "2026-11-01", "Texto nuevo.", "Pruebas de índice", "beta"));
        var third = await App.SyncAsync();
        Assert.AreEqual(1, third.Updated);
        Assert.AreEqual(0, third.Added);

        // La etiqueta "alfa" quedó sin artículos: se elimina junto con el archivo borrado.
        Assert.IsFalse(await App.WithDbAsync(db => db.BlogTags.AnyAsync(t => t.Slug == "alfa")));

        App.DeletePost("2026/11-02-indexado-dos.md");
        var fourth = await App.SyncAsync();
        Assert.AreEqual(1, fourth.Removed);
        Assert.IsFalse(await App.WithDbAsync(db => db.BlogPosts.AnyAsync(p => p.Slug == "indexado-dos")));
        var edited = await App.WithDbAsync(db => db.BlogPosts.Include(p => p.Tags).SingleAsync(p => p.Slug == "indexado-uno"));
        Assert.AreEqual("Indexado uno (editado)", edited.Title);
        Assert.ContainsSingle(edited.Tags);

        var forced = await App.SyncAsync(force: true);
        Assert.IsTrue(forced.Updated >= 1);
    }

    [TestMethod]
    public async Task Invalid_files_are_reported_without_blocking_the_rest()
    {
        App.Clock.Fixed = Noon;
        App.WritePost("2026/11-03-sin-titulo.md", "---\ndescription: \"x\"\ndate: 2026-11-03\n---\nCuerpo");
        App.WritePost("2026/11-04-Slug-Invalido.md", BlogApp.Post("Slug inválido", "2026-11-04", "x"));
        App.WritePost("2026/11-05-valido-con-errores-vecinos.md", BlogApp.Post("Válido con errores vecinos", "2026-11-05", "x"));

        var report = await App.SyncAsync();

        Assert.Contains(e => e.Contains("11-03-sin-titulo.md") && e.Contains("título"), report.Errors);
        Assert.Contains(e => e.Contains("11-04-Slug-Invalido.md"), report.Errors);
        Assert.IsTrue(await App.WithDbAsync(db => db.BlogPosts.AnyAsync(p => p.Slug == "valido-con-errores-vecinos")));

        App.DeletePost("2026/11-03-sin-titulo.md");
        App.DeletePost("2026/11-04-Slug-Invalido.md");
    }

    [TestMethod]
    public async Task Search_ignores_accents_uses_stems_and_suggests_similar_titles()
    {
        App.Clock.Fixed = Noon;
        App.WritePost("2026/11-06-guia-de-resenas-autenticas.md", BlogApp.Post("Guía de reseñas auténticas", "2026-11-06",
            "Los clientes satisfechos recomiendan el negocio a sus vecinos.", "Reputación", "opiniones"));
        await App.SyncAsync();

        await using var scope = App.Scope();
        var blog = scope.ServiceProvider.GetRequiredService<IBlogService>();

        Assert.Contains(p => p.Slug == "guia-de-resenas-autenticas", (await blog.SearchAsync("resenas autenticas", 1)).Page.Items);
        // Raíz en español: "recomendar" encuentra "recomiendan" y "vecino" encuentra "vecinos".
        Assert.Contains(p => p.Slug == "guia-de-resenas-autenticas", (await blog.SearchAsync("vecino satisfecho", 1)).Page.Items);
        // Las etiquetas también se buscan.
        Assert.Contains(p => p.Slug == "guia-de-resenas-autenticas", (await blog.SearchAsync("opiniones", 1)).Page.Items);

        var typo = await blog.SearchAsync("autentcas", 1);
        Assert.IsTrue(typo.IsFuzzy);
        Assert.Contains(p => p.Slug == "guia-de-resenas-autenticas", typo.Page.Items);

        Assert.IsEmpty((await blog.SearchAsync("xilófono submarino", 1)).Page.Items);
    }

    [TestMethod]
    public async Task Scheduled_posts_publish_themselves_on_their_date_without_reindexing()
    {
        App.Clock.Fixed = Noon;
        App.WritePost("2026/12-15-articulo-programado.md", BlogApp.Post("Artículo programado", "2026-12-15", "Pronto."));
        await App.SyncAsync();
        var browser = App.CreateBrowser();

        Assert.AreEqual(HttpStatusCode.NotFound, (await browser.GetAsync("/blog/2026/12/15/articulo-programado")).StatusCode);
        Assert.DoesNotContain("articulo-programado", await browser.GetStringAsync("/blog"));
        Assert.DoesNotContain("articulo-programado", await browser.GetStringAsync("/sitemaps/blog.xml"));

        App.Clock.Fixed = new DateTime(2026, 12, 15, 6, 0, 0, DateTimeKind.Utc); // 1:00 a. m. del 15 en Colombia
        Assert.AreEqual(HttpStatusCode.OK, (await browser.GetAsync("/blog/2026/12/15/articulo-programado")).StatusCode);
        App.Clock.Fixed = Noon;
    }

    [TestMethod]
    public async Task Post_pages_render_with_canonical_redirects_markdown_and_structured_data()
    {
        App.Clock.Fixed = Noon;
        App.WriteAuthor("ana-prueba", """
            ---
            name: "Ana Prueba"
            jobTitle: "Editora"
            links:
              - label: "LinkedIn"
                url: "https://www.linkedin.com/in/ana-prueba"
            ---
            Escribe guías para negocios.
            """);
        App.WritePost("2026/08-04-pagina-completa.md", BlogApp.Post("Página completa", "2026-08-04", """
            Introducción con el nombre {{sitio.nombre}}.

            ## Primera sección

            Texto.

            ## Segunda sección

            <!-- ancho: 30 70 -->

            | A | B |
            |---|---|
            | 1 | 2 |
            """, "Guías de prueba", "uno, dos", "Ana Prueba"));
        App.WritePost("2026/08-05-relacionado.md", BlogApp.Post("Relacionado", "2026-08-05", "Otro.", "Guías de prueba", "dos"));
        Assert.IsEmpty((await App.SyncAsync()).Errors);
        var browser = App.CreateBrowser();

        var post = await browser.GetAsync("/blog/2026/8/4/pagina-completa");
        Assert.AreEqual(HttpStatusCode.OK, post.StatusCode);
        var html = await post.Content.ReadAsStringAsync();
        Assert.Contains("\"@type\":\"BlogPosting\"", html);
        Assert.Contains("href=\"#primera-seccion\"", html); // índice generado al indexar
        Assert.Contains("id=\"segunda-seccion\"", html);
        Assert.Contains("<col style=\"width:30%\" />", html);
        Assert.DoesNotContain("{{sitio.nombre}}", html);
        Assert.Contains("Ana Prueba", html);
        Assert.Contains("/blog/2026/8/5/relacionado", html); // relacionados por etiqueta y categoría

        // Variantes de la URL redirigen a la canónica.
        var padded = await browser.GetAsync("/blog/2026/08/04/pagina-completa");
        Assert.AreEqual(HttpStatusCode.MovedPermanently, padded.StatusCode);
        Assert.AreEqual("/blog/2026/8/4/pagina-completa", padded.Headers.Location?.OriginalString);
        Assert.AreEqual(HttpStatusCode.MovedPermanently, (await browser.GetAsync("/blog/2025/1/1/pagina-completa")).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await browser.GetAsync("/blog/2026/8/4/no-existe")).StatusCode);

        var markdown = await browser.GetAsync("/blog/2026/8/4/pagina-completa.md");
        Assert.AreEqual("text/markdown", markdown.Content.Headers.ContentType?.MediaType);
        Assert.Contains("# Página completa", await markdown.Content.ReadAsStringAsync());

        foreach (var url in new[] { "/blog", "/blog/categoria/guias-de-prueba", "/blog/etiqueta/dos", "/blog/autor/ana-prueba", "/blog/buscar?q=seccion" })
        {
            var response = await browser.GetAsync(url);
            Assert.IsTrue(response.StatusCode == HttpStatusCode.OK, $"{url} devolvió {(int)response.StatusCode}");
            Assert.Contains("pagina-completa", await response.Content.ReadAsStringAsync());
        }

        Assert.AreEqual(HttpStatusCode.NotFound, (await browser.GetAsync("/blog/categoria/no-existe")).StatusCode);
        var sitemap = await browser.GetStringAsync("/sitemaps/blog.xml");
        Assert.Contains("/blog/2026/8/4/pagina-completa", sitemap);
        Assert.Contains("/sitemaps/blog.xml", await browser.GetStringAsync("/sitemap.xml"));
    }

    [TestMethod]
    public async Task Publishing_a_place_reprocesses_the_posts_of_its_municipality()
    {
        App.Clock.Fixed = Noon;
        var name = Samples.UniqueName("Mirador");
        var owner = await App.EnsureAdminAsync();
        var first = await App.CreateBusinessAsync(owner, b => { b.Kind = ListingKind.Place; b.Name = Samples.UniqueName("Plaza"); }, asAdmin: true);
        var municipality = await App.WithDbAsync(db => db.Businesses.Where(b => b.Id == first.Id).Select(b => b.MunicipalityCode).SingleAsync());
        App.WritePost("2026/11-08-con-lugar.md", BlogApp.Post("Con lugar", "2026-11-08", $"Visita {name} al atardecer.", extra: $"municipio: \"{municipality}\""));
        await App.SyncAsync();
        Assert.DoesNotContain("/lugares/", await App.WithDbAsync(db => db.BlogPosts.Where(p => p.Slug == "con-lugar").Select(p => p.Html).SingleAsync()));

        var place = await App.CreateBusinessAsync(owner, b => { b.Kind = ListingKind.Place; b.Name = name; }, asAdmin: true);
        Assert.AreEqual(1, (await App.SyncAsync()).Updated);
        Assert.Contains($"href=\"/lugares/{place.Slug}\"", await App.WithDbAsync(db => db.BlogPosts.Where(p => p.Slug == "con-lugar").Select(p => p.Html).SingleAsync()));
        App.DeletePost("2026/11-08-con-lugar.md");
    }

    [TestMethod]
    public async Task Admin_can_see_the_index_status_and_reindex()
    {
        App.Clock.Fixed = null;
        await App.EnsureAdminAsync();
        var browser = App.CreateBrowser();
        await Html.LoginAsync(browser, TestApp.AdminEmail);

        var response = await Html.PostFormAsync(browser, "/admin/blog", "/admin/blog/reindexar", new Dictionary<string, string>());
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Última indexación", await browser.GetStringAsync("/admin/blog"));
    }
}

/// <summary>Formato de los archivos del blog (sin base de datos).</summary>
[TestClass]
public sealed class BlogMarkdownProcessorTests
{
    private readonly BlogMarkdownProcessor _processor = new();
    private static readonly Dictionary<string, string> NoTokens = [];

    [TestMethod]
    public void Parses_front_matter_body_and_derived_fields()
    {
        var post = _processor.ParsePost("posts/2026/08-29-que-es-un-catalogo.md", """
            ---
            title: "Qué es un catálogo"
            description: "Descripción"
            date: 2026-08-29
            updated: 2026-09-10
            tags: "catálogo, ventas, Catálogo"
            hideCta: true
            ---
            ## Para qué sirve

            Uno dos tres cuatro.

            - [ ] tarea pendiente
            """, new Dictionary<string, string> { ["x"] = "y" });

        Assert.AreEqual("que-es-un-catalogo", post.Slug);
        Assert.AreEqual(new DateOnly(2026, 8, 29), post.PublishedOn);
        Assert.AreEqual(new DateOnly(2026, 9, 10), post.UpdatedOn);
        CollectionAssert.AreEqual(new[] { "catálogo", "ventas" }, post.Tags.ToArray()); // sin repetir la misma etiqueta con otra grafía
        Assert.IsTrue(post.HideCta);
        Assert.AreEqual("Qué es un catálogo", post.ImageAlt);
        Assert.AreEqual(1, post.ReadingMinutes);
        Assert.ContainsSingle(post.Toc);
        Assert.AreEqual("para-que-sirve", post.Toc[0].Id);
        Assert.Contains("aria-hidden=\"true\"", post.Html);
        Assert.DoesNotContain("##", post.PlainText);
    }

    [TestMethod]
    public void Date_falls_back_to_the_file_name_and_yaml_lists_are_accepted()
    {
        var post = _processor.ParsePost("posts/2026/10-03-desde-el-archivo.md", """
            ---
            title: "T"
            description: "D"
            tags:
              - uno
              - dos
            ---
            Cuerpo
            """, NoTokens);

        Assert.AreEqual(new DateOnly(2026, 10, 3), post.PublishedOn);
        CollectionAssert.AreEqual(new[] { "uno", "dos" }, post.Tags.ToArray());
    }

    [TestMethod]
    [DataRow("2026-10-03", 3)]
    [DataRow("2026-10-03 23:30", 3)]
    [DataRow("2026-10-04T02:00:00Z", 3)]
    [DataRow("2026-10-03T23:30:00-05:00", 3)]
    [DataRow("2026-10-04T05:00:00Z", 4)]
    public void Date_never_depends_on_the_server_time_zone(string date, int expectedDay)
    {
        var post = _processor.ParsePost("posts/2026/10-03-fecha.md", $"""
            ---
            title: "T"
            description: "D"
            date: "{date}"
            ---
            Cuerpo
            """, NoTokens);

        Assert.AreEqual(new DateOnly(2026, 10, expectedDay), post.PublishedOn);
    }

    [TestMethod]
    public void Tokens_are_replaced_and_unknown_ones_are_left_visible()
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["planes.desde"] = "$ 35.900" };
        Assert.AreEqual("Desde $ 35.900 o {{otro}}", BlogMarkdownProcessor.ReplaceTokens("Desde {{ planes.desde }} o {{otro}}", tokens));
    }

    [TestMethod]
    public void Only_the_tokens_a_file_uses_enter_its_fingerprint() =>
        CollectionAssert.AreEqual(new[] { "planes.desde", "sitio.nombre" }, BlogMarkdownProcessor.UsedTokens("{{ Sitio.Nombre }} desde {{planes.desde}} en {{sitio.nombre}}").ToArray());

    [TestMethod]
    [DataRow("posts/2026/mi-post.md")]
    [DataRow("posts/2026/08-29-Con-Mayusculas.md")]
    [DataRow("posts/2026/08-29-con-tildé.md")]
    public void Invalid_file_names_are_rejected(string path) =>
        Assert.ThrowsExactly<BlogContentException>(() => _processor.ParsePost(path, "---\ntitle: T\ndescription: D\ndate: 2026-01-01\n---\nx", NoTokens));

    [TestMethod]
    public void Image_blocks_render_as_figures()
    {
        var post = _processor.ParsePost("posts/2026/01-01-imagenes.md", """
            ---
            title: "T"
            description: "D"
            ---
            :::imagen-columnas mediana
            ![Uno](/img/a.webp "Pie uno")
            ![Dos](/img/b.webp)
            :::
            """, NoTokens);

        Assert.Contains("blog-media blog-media--columns blog-media--cols-2 blog-media--md", post.Html);
        Assert.Contains("<figcaption>Pie uno</figcaption>", post.Html);
        Assert.Contains("alt=\"Dos\"", post.Html);
    }

    private static readonly BlogPlaceRef[] Places =
    [
        new("Las Bóvedas", "/lugares/las-bovedas", "13001"),
        new("Playa Blanca (Barú)", "/lugares/playa-blanca", "13001"),
        new("Plaza de Bolívar", "/lugares/bolivar-bogota", "11001")
    ];

    private string RenderPlaces(string body, string frontMatter = "municipio: \"13001\"") =>
        _processor.ParsePost("posts/2026/01-01-lugares.md", $"---\ntitle: T\ndescription: D\n{frontMatter}\n---\n{body}", NoTokens, Places).Html;

    [TestMethod]
    public void First_mention_of_a_registered_place_is_linked_once_and_only_in_its_municipality()
    {
        var html = RenderPlaces("Ve a las bovedas, a **Playa Blanca** y a Las Bóvedas. [Las Bóvedas](/x) y Plaza de Bolívar.");

        Assert.Contains("<a href=\"/lugares/las-bovedas\">las bovedas</a>", html);
        Assert.Contains("<strong><a href=\"/lugares/playa-blanca\">Playa Blanca</a></strong>", html);
        Assert.AreEqual(2, html.Split("/lugares/").Length - 1);
        Assert.Contains(" y a Las Bóvedas. ", html);
        Assert.DoesNotContain("/lugares/", RenderPlaces("Las Bóvedas", "tags: x"));
    }

    [TestMethod]
    public void Place_cards_link_their_heading_and_profile_only_when_registered()
    {
        var html = RenderPlaces("""
            :::lugar Las Bóvedas
            ![Arcos](/img/a.webp "Arcos | Ana · CC BY 4.0"){fuente="https://commons.wikimedia.org/wiki/File:A.jpg"}

            ### 1. Las Bóvedas

            Las Bóvedas tienen arcos.
            :::

            :::lugar Volcán lejano
            ### Volcán lejano
            :::

            ### 2. Playa Blanca
            """);

        Assert.Contains("<a href=\"/lugares/las-bovedas\">1. Las Bóvedas</a></h3>", html);
        Assert.Contains("Ver la ficha de Las Bóvedas</a>", html);
        Assert.Contains("<p>Las Bóvedas tienen arcos.</p>", html); // la tarjeta ya enlaza
        Assert.Contains("href=\"https://commons.wikimedia.org/wiki/File:A.jpg\"", html);
        Assert.Contains("data-caption=\"Arcos · Foto: Ana · CC BY 4.0\"", html);
        Assert.DoesNotContain("Ver la ficha de Volc", html);
        Assert.Contains("<a href=\"/lugares/playa-blanca\">2. Playa Blanca</a>", html);
    }

    [TestMethod]
    public void Carousel_renders_slides_and_unsafe_sources_are_not_linked()
    {
        var html = RenderPlaces(":::imagen-carrusel\n![A](/a.webp \"A | Ana\"){fuente=\"javascript:alert(1)\"}\n![B](/b.webp)\n:::");

        Assert.Contains("data-gallery-carousel", html);
        Assert.Contains("1 de 2", html);
        Assert.DoesNotContain("javascript:", html);
    }
}
