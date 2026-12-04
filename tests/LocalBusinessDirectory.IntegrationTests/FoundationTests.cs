using System.Net;
using LocalBusinessDirectory.Application.Geography;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.Infrastructure.Services;
using LocalBusinessDirectory.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>US-001, US-002, US-007, US-025.</summary>
[TestClass]
public sealed class FoundationTests : AppTestBase<TestApp>
{
    [TestMethod]
    public async Task Health_endpoint_reports_healthy_database()
    {
        var response = await App.CreateBrowser().GetAsync("/health");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("Healthy", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Unknown_route_renders_custom_404_page()
    {
        var response = await App.CreateBrowser().GetAsync("/esta-ruta-no-existe");
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Página no encontrada", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Migrations_create_required_postgres_extensions()
    {
        var extensions = await App.WithDbAsync(db => db.Database.SqlQueryRaw<string>("SELECT extname AS \"Value\" FROM pg_extension").ToListAsync());
        Assert.Contains("postgis", extensions);
        Assert.Contains("unaccent", extensions);
        Assert.Contains("pg_trgm", extensions);
    }

    [TestMethod]
    public async Task Divipola_seed_loads_33_departments_and_1122_municipalities_idempotently()
    {
        await using (var scope = App.Scope())
        {
            await scope.ServiceProvider.GetRequiredService<IDatabaseSeeder>().SeedAsync();
        }

        var (departments, municipalities, categories) = await App.WithDbAsync(async db =>
            (await db.Departments.CountAsync(), await db.Municipalities.CountAsync(), await db.Categories.CountAsync()));
        Assert.AreEqual(33, departments);
        Assert.AreEqual(1122, municipalities);
        Assert.IsTrue(categories > 50);

        var cartagena = await App.WithDbAsync(db => db.Municipalities.Include(m => m.Department).SingleAsync(m => m.Code == "13001"));
        Assert.AreEqual("Cartagena de Indias", cartagena.Name);
        Assert.AreEqual("Bolívar", cartagena.Department.Name);
    }

    [TestMethod]
    public async Task Nearest_municipality_to_cartagena_coordinates_is_cartagena()
    {
        await using var scope = App.Scope();
        var geography = scope.ServiceProvider.GetRequiredService<IGeographyService>();
        var nearest = await geography.FindNearestMunicipalityAsync(10.3910, -75.4794);
        Assert.AreEqual("13001", nearest?.Code);
    }

    [TestMethod]
    public async Task Municipality_selector_returns_options_for_department()
    {
        var html = await App.CreateBrowser().GetStringAsync("/geo/municipios?departamento=13");
        Assert.Contains("Cartagena de Indias", html);
        Assert.Contains("value=\"13001\"", html);
        var empty = await App.CreateBrowser().GetStringAsync("/geo/municipios?departamento=99");
        Assert.DoesNotContain("value=\"13001\"", empty);
    }

    [TestMethod]
    public async Task Email_outbox_is_dispatched_to_pickup_directory_with_encoded_content()
    {
        await using var scope = App.Scope();
        var queue = scope.ServiceProvider.GetRequiredService<IEmailQueue>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var to = Samples.Email("mail");
        queue.Enqueue(to, EmailTemplates.NewReview("<b>Dueño</b>", "Tienda <script>", 5, "https://localhost/x"));
        await db.SaveChangesAsync();

        var message = await db.EmailMessages.SingleAsync(m => m.ToAddress == to);
        Assert.AreEqual(EmailStatus.Pending, message.Status);
        Assert.DoesNotContain("<script>", message.HtmlBody);
        Assert.Contains("&lt;script&gt;", message.HtmlBody);

        // El despachador procesa lotes (del más antiguo al más nuevo): otras pruebas pueden haber dejado correos en cola.
        for (var batch = 0; batch < 20 && message.Status == EmailStatus.Pending; batch++)
        {
            await scope.ServiceProvider.GetRequiredService<IEmailDispatcher>().DispatchPendingAsync();
            await db.Entry(message).ReloadAsync();
        }

        Assert.AreEqual(EmailStatus.Sent, message.Status);
        Assert.IsNotNull(message.SentAt);
        Assert.Contains(f => f.Contains(message.Id.ToString("N")), Directory.GetFiles(App.MailRoot, "*.eml"));
    }

    [TestMethod]
    public void Email_queue_rejects_invalid_addresses()
    {
        using var scope = App.Services.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<IEmailQueue>();
        Assert.ThrowsExactly<ArgumentException>(() => queue.Enqueue("no-es-un-correo", EmailTemplates.PasswordChanged("x")));
    }

    [TestMethod]
    public async Task Html_responses_include_security_headers_and_csp_nonce()
    {
        var response = await App.CreateBrowser().GetAsync("/");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.AreEqual("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.Contains("'nonce-", csp);
        var nonce = csp.Split("'nonce-")[1].Split('\'')[0];
        Assert.Contains($"nonce=\"{nonce}\"", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Versioned_static_assets_are_compressed_and_cached_long_term()
    {
        var client = App.CreateBrowser();
        var html = await client.GetStringAsync("/");
        var cssUrl = System.Text.RegularExpressions.Regex.Match(html, "href=\"(/css/site\\.css\\?v=[^\"]+)\"").Groups[1].Value;
        Assert.IsFalse(string.IsNullOrEmpty(cssUrl));
        using var request = new HttpRequestMessage(HttpMethod.Get, cssUrl);
        request.Headers.AcceptEncoding.ParseAdd("br");
        var response = await client.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("immutable", response.Headers.CacheControl!.ToString());
        Assert.Contains("br", response.Content.Headers.ContentEncoding);
    }
}
