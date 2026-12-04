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

[CollectionDefinition(Name)]
public sealed class BlogCollection : ICollectionFixture<BlogApp>
{
    public const string Name = "blog";
}

[Collection(BlogCollection.Name)]
public sealed class BlogTests(BlogApp app)
{
    private static readonly DateTime Noon = new(2026, 11, 29, 17, 0, 0, DateTimeKind.Utc); // 12:00 en Colombia

    [Fact]
    public async Task Sync_only_reprocesses_changed_files_and_removes_deleted_ones()
    {
        app.Clock.Fixed = Noon;
        app.WritePost("2026/11-01-indexado-uno.md", BlogApp.Post("Indexado uno", "2026-11-01", "Texto uno.", "Pruebas de índice", "alfa, beta"));
        app.WritePost("2026/11-02-indexado-dos.md", BlogApp.Post("Indexado dos", "2026-11-02", "Texto dos.", "Pruebas de índice", "beta"));

        var first = await app.SyncAsync();
        Assert.Empty(first.Errors);
        Assert.True(first.Added >= 2);

        var second = await app.SyncAsync();
        Assert.Equal(0, second.Added + second.Updated + second.Removed);

        app.WritePost("2026/11-01-indexado-uno.md", BlogApp.Post("Indexado uno (editado)", "2026-11-01", "Texto nuevo.", "Pruebas de índice", "beta"));
        var third = await app.SyncAsync();
        Assert.Equal(1, third.Updated);
        Assert.Equal(0, third.Added);

        // La etiqueta "alfa" quedó sin artículos: se elimina junto con el archivo borrado.
        Assert.False(await app.WithDbAsync(db => db.BlogTags.AnyAsync(t => t.Slug == "alfa")));

        app.DeletePost("2026/11-02-indexado-dos.md");
        var fourth = await app.SyncAsync();
        Assert.Equal(1, fourth.Removed);
        Assert.False(await app.WithDbAsync(db => db.BlogPosts.AnyAsync(p => p.Slug == "indexado-dos")));
        var edited = await app.WithDbAsync(db => db.BlogPosts.Include(p => p.Tags).SingleAsync(p => p.Slug == "indexado-uno"));
        Assert.Equal("Indexado uno (editado)", edited.Title);
        Assert.Single(edited.Tags);

        var forced = await app.SyncAsync(force: true);
        Assert.True(forced.Updated >= 1);
    }

    [Fact]
    public async Task Invalid_files_are_reported_without_blocking_the_rest()
    {
        app.Clock.Fixed = Noon;
        app.WritePost("2026/11-03-sin-titulo.md", "---\ndescription: \"x\"\ndate: 2026-11-03\n---\nCuerpo");
        app.WritePost("2026/11-04-Slug-Invalido.md", BlogApp.Post("Slug inválido", "2026-11-04", "x"));
        app.WritePost("2026/11-05-valido-con-errores-vecinos.md", BlogApp.Post("Válido con errores vecinos", "2026-11-05", "x"));

        var report = await app.SyncAsync();

        Assert.Contains(report.Errors, e => e.Contains("11-03-sin-titulo.md") && e.Contains("título"));
        Assert.Contains(report.Errors, e => e.Contains("11-04-Slug-Invalido.md"));
        Assert.True(await app.WithDbAsync(db => db.BlogPosts.AnyAsync(p => p.Slug == "valido-con-errores-vecinos")));

        app.DeletePost("2026/11-03-sin-titulo.md");
        app.DeletePost("2026/11-04-Slug-Invalido.md");
    }

    [Fact]
    public async Task Search_ignores_accents_uses_stems_and_suggests_similar_titles()
    {
        app.Clock.Fixed = Noon;
        app.WritePost("2026/11-06-guia-de-resenas-autenticas.md", BlogApp.Post("Guía de reseñas auténticas", "2026-11-06",
            "Los clientes satisfechos recomiendan el negocio a sus vecinos.", "Reputación", "opiniones"));
        await app.SyncAsync();

        await using var scope = app.Scope();
        var blog = scope.ServiceProvider.GetRequiredService<IBlogService>();

        Assert.Contains((await blog.SearchAsync("resenas autenticas", 1)).Page.Items, p => p.Slug == "guia-de-resenas-autenticas");
        // Raíz en español: "recomendar" encuentra "recomiendan" y "vecino" encuentra "vecinos".
        Assert.Contains((await blog.SearchAsync("vecino satisfecho", 1)).Page.Items, p => p.Slug == "guia-de-resenas-autenticas");
        // Las etiquetas también se buscan.
        Assert.Contains((await blog.SearchAsync("opiniones", 1)).Page.Items, p => p.Slug == "guia-de-resenas-autenticas");

        var typo = await blog.SearchAsync("autentcas", 1);
        Assert.True(typo.IsFuzzy);
        Assert.Contains(typo.Page.Items, p => p.Slug == "guia-de-resenas-autenticas");

        Assert.Empty((await blog.SearchAsync("xilófono submarino", 1)).Page.Items);
    }

    [Fact]
    public async Task Scheduled_posts_publish_themselves_on_their_date_without_reindexing()
    {
        app.Clock.Fixed = Noon;
        app.WritePost("2026/12-15-articulo-programado.md", BlogApp.Post("Artículo programado", "2026-12-15", "Pronto."));
        await app.SyncAsync();
        var browser = app.CreateBrowser();

        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/blog/2026/12/15/articulo-programado")).StatusCode);
        Assert.DoesNotContain("articulo-programado", await browser.GetStringAsync("/blog"));
        Assert.DoesNotContain("articulo-programado", await browser.GetStringAsync("/sitemaps/blog.xml"));

        app.Clock.Fixed = new DateTime(2026, 12, 15, 6, 0, 0, DateTimeKind.Utc); // 1:00 a. m. del 15 en Colombia
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/blog/2026/12/15/articulo-programado")).StatusCode);
        app.Clock.Fixed = Noon;
    }

    [Fact]
    public async Task Post_pages_render_with_canonical_redirects_markdown_and_structured_data()
    {
        app.Clock.Fixed = Noon;
        app.WriteAuthor("ana-prueba", """
            ---
            name: "Ana Prueba"
            jobTitle: "Editora"
            links:
              - label: "LinkedIn"
                url: "https://www.linkedin.com/in/ana-prueba"
            ---
            Escribe guías para negocios.
            """);
        app.WritePost("2026/08-04-pagina-completa.md", BlogApp.Post("Página completa", "2026-08-04", """
            Introducción con el nombre {{sitio.nombre}}.

            ## Primera sección

            Texto.

            ## Segunda sección

            <!-- ancho: 30 70 -->

            | A | B |
            |---|---|
            | 1 | 2 |
            """, "Guías de prueba", "uno, dos", "Ana Prueba"));
        app.WritePost("2026/08-05-relacionado.md", BlogApp.Post("Relacionado", "2026-08-05", "Otro.", "Guías de prueba", "dos"));
        Assert.Empty((await app.SyncAsync()).Errors);
        var browser = app.CreateBrowser();

        var post = await browser.GetAsync("/blog/2026/8/4/pagina-completa");
        Assert.Equal(HttpStatusCode.OK, post.StatusCode);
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
        Assert.Equal(HttpStatusCode.MovedPermanently, padded.StatusCode);
        Assert.Equal("/blog/2026/8/4/pagina-completa", padded.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.MovedPermanently, (await browser.GetAsync("/blog/2025/1/1/pagina-completa")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/blog/2026/8/4/no-existe")).StatusCode);

        var markdown = await browser.GetAsync("/blog/2026/8/4/pagina-completa.md");
        Assert.Equal("text/markdown", markdown.Content.Headers.ContentType?.MediaType);
        Assert.Contains("# Página completa", await markdown.Content.ReadAsStringAsync());

        foreach (var url in new[] { "/blog", "/blog/categoria/guias-de-prueba", "/blog/etiqueta/dos", "/blog/autor/ana-prueba", "/blog/buscar?q=seccion" })
        {
            var response = await browser.GetAsync(url);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} devolvió {(int)response.StatusCode}");
            Assert.Contains("pagina-completa", await response.Content.ReadAsStringAsync());
        }

        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/blog/categoria/no-existe")).StatusCode);
        var sitemap = await browser.GetStringAsync("/sitemaps/blog.xml");
        Assert.Contains("/blog/2026/8/4/pagina-completa", sitemap);
        Assert.Contains("/sitemaps/blog.xml", await browser.GetStringAsync("/sitemap.xml"));
    }

    [Fact]
    public async Task Publishing_a_place_reprocesses_the_posts_of_its_municipality()
    {
        app.Clock.Fixed = Noon;
        var name = Samples.UniqueName("Mirador");
        var owner = await app.EnsureAdminAsync();
        var first = await app.CreateBusinessAsync(owner, b => { b.Kind = ListingKind.Place; b.Name = Samples.UniqueName("Plaza"); }, asAdmin: true);
        var municipality = await app.WithDbAsync(db => db.Businesses.Where(b => b.Id == first.Id).Select(b => b.MunicipalityCode).SingleAsync());
        app.WritePost("2026/11-08-con-lugar.md", BlogApp.Post("Con lugar", "2026-11-08", $"Visita {name} al atardecer.", extra: $"municipio: \"{municipality}\""));
        await app.SyncAsync();
        Assert.DoesNotContain("/lugares/", await app.WithDbAsync(db => db.BlogPosts.Where(p => p.Slug == "con-lugar").Select(p => p.Html).SingleAsync()));

        var place = await app.CreateBusinessAsync(owner, b => { b.Kind = ListingKind.Place; b.Name = name; }, asAdmin: true);
        Assert.Equal(1, (await app.SyncAsync()).Updated);
        Assert.Contains($"href=\"/lugares/{place.Slug}\"", await app.WithDbAsync(db => db.BlogPosts.Where(p => p.Slug == "con-lugar").Select(p => p.Html).SingleAsync()));
        app.DeletePost("2026/11-08-con-lugar.md");
    }

    [Fact]
    public async Task Admin_can_see_the_index_status_and_reindex()
    {
        app.Clock.Fixed = null;
        await app.EnsureAdminAsync();
        var browser = app.CreateBrowser();
        await Html.LoginAsync(browser, TestApp.AdminEmail);

        var response = await Html.PostFormAsync(browser, "/admin/blog", "/admin/blog/reindexar", new Dictionary<string, string>());
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Última indexación", await browser.GetStringAsync("/admin/blog"));
    }
}

/// <summary>Formato de los archivos del blog (sin base de datos).</summary>
public sealed class BlogMarkdownProcessorTests
{
    private readonly BlogMarkdownProcessor _processor = new();
    private static readonly Dictionary<string, string> NoTokens = [];

    [Fact]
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

        Assert.Equal("que-es-un-catalogo", post.Slug);
        Assert.Equal(new DateOnly(2026, 8, 29), post.PublishedOn);
        Assert.Equal(new DateOnly(2026, 9, 10), post.UpdatedOn);
        Assert.Equal(["catálogo", "ventas"], post.Tags); // sin repetir la misma etiqueta con otra grafía
        Assert.True(post.HideCta);
        Assert.Equal("Qué es un catálogo", post.ImageAlt);
        Assert.Equal(1, post.ReadingMinutes);
        Assert.Single(post.Toc);
        Assert.Equal("para-que-sirve", post.Toc[0].Id);
        Assert.Contains("aria-hidden=\"true\"", post.Html);
        Assert.DoesNotContain("##", post.PlainText);
    }

    [Fact]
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

        Assert.Equal(new DateOnly(2026, 10, 3), post.PublishedOn);
        Assert.Equal(["uno", "dos"], post.Tags);
    }

    [Fact]
    public void Tokens_are_replaced_and_unknown_ones_are_left_visible()
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["planes.desde"] = "$ 35.900" };
        Assert.Equal("Desde $ 35.900 o {{otro}}", BlogMarkdownProcessor.ReplaceTokens("Desde {{ planes.desde }} o {{otro}}", tokens));
    }

    [Fact]
    public void Only_the_tokens_a_file_uses_enter_its_fingerprint() =>
        Assert.Equal(["planes.desde", "sitio.nombre"], BlogMarkdownProcessor.UsedTokens("{{ Sitio.Nombre }} desde {{planes.desde}} en {{sitio.nombre}}"));

    [Theory]
    [InlineData("posts/2026/mi-post.md")]
    [InlineData("posts/2026/08-29-Con-Mayusculas.md")]
    [InlineData("posts/2026/08-29-con-tildé.md")]
    public void Invalid_file_names_are_rejected(string path) =>
        Assert.Throws<BlogContentException>(() => _processor.ParsePost(path, "---\ntitle: T\ndescription: D\ndate: 2026-01-01\n---\nx", NoTokens));

    [Fact]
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

    [Fact]
    public void First_mention_of_a_registered_place_is_linked_once_and_only_in_its_municipality()
    {
        var html = RenderPlaces("Ve a las bovedas, a **Playa Blanca** y a Las Bóvedas. [Las Bóvedas](/x) y Plaza de Bolívar.");

        Assert.Contains("<a href=\"/lugares/las-bovedas\">las bovedas</a>", html);
        Assert.Contains("<strong><a href=\"/lugares/playa-blanca\">Playa Blanca</a></strong>", html);
        Assert.Equal(2, html.Split("/lugares/").Length - 1);
        Assert.Contains(" y a Las Bóvedas. ", html);
        Assert.DoesNotContain("/lugares/", RenderPlaces("Las Bóvedas", "tags: x"));
    }

    [Fact]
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

    [Fact]
    public void Carousel_renders_slides_and_unsafe_sources_are_not_linked()
    {
        var html = RenderPlaces(":::imagen-carrusel\n![A](/a.webp \"A | Ana\"){fuente=\"javascript:alert(1)\"}\n![B](/b.webp)\n:::");

        Assert.Contains("data-gallery-carousel", html);
        Assert.Contains("1 de 2", html);
        Assert.DoesNotContain("javascript:", html);
    }
}
