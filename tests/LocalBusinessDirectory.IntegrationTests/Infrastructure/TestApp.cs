using System.Net;
using System.Text.RegularExpressions;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace LocalBusinessDirectory.IntegrationTests.Infrastructure;

/// <summary>Reloj controlable: por defecto devuelve la hora real.</summary>
public sealed class TestClock : IClock
{
    public DateTime? Fixed { get; set; }
    public DateTime UtcNow => Fixed ?? DateTime.UtcNow;
}

/// <summary>
/// Aplicación completa sobre una base de datos PostgreSQL+PostGIS efímera (se crea, migra y elimina por ejecución).
/// La conexión base se toma de LBD_TEST_CONNECTION o del clúster local de desarrollo (.tools/pgpass.txt, puerto 5433).
/// </summary>
public class TestApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@pruebas.test";
    public const string DefaultPassword = "Clave-Segura-2026!";

    private readonly string _databaseName = $"lbd_test_{Guid.NewGuid():N}";
    private readonly Dictionary<string, string?> _overrides;

    public TestApp() : this(new Dictionary<string, string?>())
    {
    }

    protected TestApp(Dictionary<string, string?> overrides)
    {
        _overrides = overrides;
        ConnectionString = new NpgsqlConnectionStringBuilder(BaseConnectionString()) { Database = _databaseName }.ConnectionString;
        StorageRoot = Path.Combine(Path.GetTempPath(), "lbd-tests", _databaseName, "media");
        MailRoot = Path.Combine(Path.GetTempPath(), "lbd-tests", _databaseName, "mail");
    }

    public string ConnectionString { get; }
    public string StorageRoot { get; }
    public string MailRoot { get; }
    public TestClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ConnectionString,
            ["Database:MigrateOnStartup"] = "true",
            ["Database:SeedOnStartup"] = "true",
            ["App:BaseUrl"] = "https://localhost",
            ["Email:DispatcherEnabled"] = "false",
            ["Email:PickupDirectory"] = MailRoot,
            ["SmtpSettings:Host"] = "", // las pruebas nunca envían correos reales: se escriben como .eml
            ["Maintenance:Enabled"] = "false",
            ["Storage:RootPath"] = StorageRoot,
            ["Analytics:VisitorHashKey"] = "clave-de-pruebas-para-hmac-0123456789",
            ["Security:AuthRequestsPerMinute"] = "10000",
            ["Security:WritesPerMinute"] = "10000",
            ["Security:SessionValidationCacheSeconds"] = "30",
            ["Bootstrap:AdminEmails:0"] = AdminEmail,
            ["GoogleMaps:ApiKey"] = ""
        };
        foreach (var (key, value) in _overrides)
        {
            settings[key] = value;
        }

        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IClock>(Clock);
        });
    }

    public async Task InitializeAsync()
    {
        await using (var connection = new NpgsqlConnection(BaseConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{_databaseName}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        // Arranca el host: aplica migraciones y semillas.
        _ = Server;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(BaseConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
        try
        {
            Directory.Delete(Path.Combine(Path.GetTempPath(), "lbd-tests", _databaseName), recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
    }

    public HttpClient CreateBrowser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    public AsyncServiceScope Scope() => Services.CreateAsyncScope();

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = Scope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task WithDbAsync(Func<AppDbContext, Task> action)
    {
        await using var scope = Scope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>Crea un usuario con contraseña; opcionalmente con correo verificado.</summary>
    public async Task<Guid> CreateUserAsync(string email, bool verified = true, string password = DefaultPassword, string name = "Usuario de prueba")
    {
        await using var scope = Scope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var result = await auth.RegisterAsync(new RegisterInput
        {
            DisplayName = name,
            Email = email,
            Password = password,
            ConfirmPassword = password,
            AcceptTerms = true
        }, RequestContext.Empty);
        Assert.True(result.Succeeded, result.FirstError);
        if (verified)
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Id == result.Value!.UserId);
            user.EmailVerifiedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            if (string.Equals(email, AdminEmail, StringComparison.OrdinalIgnoreCase))
            {
                await scope.ServiceProvider.GetRequiredService<IAdminBootstrapService>().ApplyAllAsync();
            }
        }

        return result.Value!.UserId;
    }

    public async Task<Guid> EnsureAdminAsync()
    {
        var existing = await WithDbAsync(db => db.Users.Where(u => u.NormalizedEmail == User.NormalizeEmail(AdminEmail)).Select(u => (Guid?)u.Id).FirstOrDefaultAsync());
        return existing ?? await CreateUserAsync(AdminEmail);
    }

    /// <summary>Registra un negocio a través del servicio de aplicación.</summary>
    public async Task<BusinessRegistrationResult> CreateBusinessAsync(Guid ownerId, Action<BusinessInput>? customize = null, bool asAdmin = false)
    {
        await using var scope = Scope();
        var service = scope.ServiceProvider.GetRequiredService<IBusinessService>();
        var input = Samples.Business();
        input.PrimaryCategoryId = await CategoryIdAsync("restaurantes");
        customize?.Invoke(input);
        var result = await service.RegisterAsync(new Actor(ownerId, asAdmin), input);
        Assert.True(result.Succeeded, string.Join(" | ", result.Errors.Select(e => $"{e.Field}: {e.Message}")));
        return result.Value!;
    }

    /// <summary>Activa un plan de pago (solicitud del dueño + pago confirmado por un administrador).</summary>
    public async Task ActivatePlanAsync(Guid ownerId, Guid businessId, string planCode = "profesional")
    {
        var adminId = await EnsureAdminAsync();
        await using var scope = Scope();
        var billing = scope.ServiceProvider.GetRequiredService<IBillingService>();
        var planId = await WithDbAsync(db => db.SubscriptionPlans.Where(p => p.Code == planCode).Select(p => p.Id).SingleAsync());
        Assert.True((await billing.RequestSubscriptionAsync(new Actor(ownerId, false), businessId, planId, 1)).Succeeded);
        var orderId = await WithDbAsync(db => db.BillingOrders.Where(o => o.BusinessId == businessId && o.Status == Domain.Monetization.OrderStatus.Pending)
            .OrderByDescending(o => o.CreatedAt).Select(o => o.Id).FirstAsync());
        Assert.True((await billing.ConfirmPaymentAsync(new Actor(adminId, true), orderId, new ConfirmPaymentInput { PaymentReference = $"PLAN-{planCode}" })).Succeeded);
    }

    public async Task<int> CategoryIdAsync(string slug) =>
        await WithDbAsync(db => db.Categories.Where(c => c.Slug == slug).Select(c => c.Id).SingleAsync());

    private static string BaseConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("LBD_TEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return fromEnv;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, ".tools", "pgpass.txt")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException("Configure LBD_TEST_CONNECTION o el clúster local (.tools/pgpass.txt).");
        }

        var password = File.ReadAllText(Path.Combine(directory.FullName, ".tools", "pgpass.txt")).Trim();
        return $"Host=localhost;Port=5433;Database=postgres;Username=postgres;Password={password}";
    }
}

[CollectionDefinition(Name)]
public sealed class AppCollection : ICollectionFixture<TestApp>
{
    public const string Name = "app";
}

public static class Samples
{
    private static int _counter;

    public static string Email(string prefix = "user") => $"{prefix}.{Interlocked.Increment(ref _counter)}.{Guid.NewGuid().ToString("N")[..10]}@pruebas.test";

    public static string UniqueName(string baseName) => $"{baseName} {Guid.NewGuid().ToString("N")[..6]}";

    /// <summary>Negocio válido en Cartagena de Indias (Bolívar).</summary>
    public static BusinessInput Business() => new()
    {
        Name = UniqueName("Negocio de prueba"),
        ShortDescription = "Descripción corta suficientemente larga para pasar la validación.",
        Description = "Descripción detallada del negocio.",
        PrimaryCategoryId = null,
        DepartmentCode = "13",
        MunicipalityCode = "13001",
        Address = "Calle 34 # 3-76",
        Neighborhood = "Centro",
        Latitude = 10.4236 + Random.Shared.NextDouble() / 1000,
        Longitude = -75.5486 + Random.Shared.NextDouble() / 1000,
        Phone = null,
        WhatsApp = null,
        Email = "contacto@negocio.test"
    };
}

public static class Html
{
    private static readonly Regex TokenRegex = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"", RegexOptions.Compiled);

    public static async Task<string> GetTokenAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {url} devolvió {(int)response.StatusCode}");
        var html = await response.Content.ReadAsStringAsync();
        var match = TokenRegex.Match(html);
        Assert.True(match.Success, $"No se encontró token antifalsificación en {url}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    public static async Task<HttpResponseMessage> PostFormAsync(HttpClient client, string formUrl, string postUrl, IDictionary<string, string> fields)
    {
        var token = await GetTokenAsync(client, formUrl);
        var data = new List<KeyValuePair<string, string>>(fields) { new("__RequestVerificationToken", token) };
        return await client.PostAsync(postUrl, new FormUrlEncodedContent(data));
    }

    public static async Task LoginAsync(HttpClient client, string email, string password = TestApp.DefaultPassword)
    {
        var response = await PostFormAsync(client, "/cuenta/ingresar", "/cuenta/ingresar", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
}
