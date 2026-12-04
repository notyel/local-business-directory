// Carga idempotente de lugares de interés con su contenido editorial y su galería de fotos libres.
// Uso: dotnet run --project tools/PlaceContent -- --admin <correo> [--datos <archivo.json>] [--solo <nombre>] [--sin-fotos]
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalBusinessDirectory.Application;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Infrastructure;
using LocalBusinessDirectory.Infrastructure.Persistence;
using LocalBusinessDirectory.Tools.PlaceContent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var options = CliOptions.Parse(args);
if (options is null)
{
    Console.Error.WriteLine("Uso: --admin <correo> [--datos <archivo.json>] [--solo <nombre>] [--sin-fotos] [--entorno <Development|Production>]");
    return 2;
}

var repoRoot = FindRepoRoot(AppContext.BaseDirectory) ?? FindRepoRoot(Directory.GetCurrentDirectory())
               ?? throw new InvalidOperationException("No se encontró la raíz del repositorio (LocalBusinessDirectory.slnx).");
var web = Path.Combine(repoRoot, "src", "LocalBusinessDirectory.Web");
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = web, EnvironmentName = options.Environment, Args = [] });
builder.Configuration.AddJsonFile(Path.Combine(web, "appsettings.json"), optional: false)
    .AddJsonFile(Path.Combine(web, $"appsettings.{options.Environment}.json"), optional: true)
    .AddUserSecrets<CliOptions>(optional: true)
    .AddEnvironmentVariables();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
// Solo se usan los servicios de lugares y galería: no se valida todo el contenedor de la aplicación web.
builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = false, ValidateScopes = false }));
using var host = builder.Build();

var dataPath = options.DataPath ?? Path.Combine(AppContext.BaseDirectory, "cartagena.json");
var data = JsonSerializer.Deserialize<ContentFile>(await File.ReadAllTextAsync(dataPath), ContentFile.Json)
           ?? throw new InvalidOperationException($"Archivo de datos vacío: {dataPath}");

Guid adminId;
await using (var scope = host.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var normalized = User.NormalizeEmail(options.AdminEmail);
    adminId = await db.Users.Where(u => u.NormalizedEmail == normalized && u.Roles.Any(r => r.Role.Name == RoleNames.Admin))
        .Select(u => u.Id).FirstOrDefaultAsync();
    if (adminId == Guid.Empty)
    {
        Console.Error.WriteLine($"No existe un administrador con el correo {options.AdminEmail}.");
        return 1;
    }
}

var actor = new Actor(adminId, IsAdmin: true);
var places = data.Places.Where(p => options.Only is null || p.Name.Equals(options.Only, StringComparison.OrdinalIgnoreCase)).ToList();
if (places.Count == 0)
{
    Console.Error.WriteLine("Ningún lugar coincide con --solo.");
    return 1;
}

var failures = 0;
foreach (var place in places)
{
    try
    {
        var ok = await PlaceLoader.LoadAsync(host.Services, actor, data, place, options.SkipPhotos);
        failures += ok ? 0 : 1;
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"  ✗ {place.Name}: {ex.Message}");
    }
}

Console.WriteLine(failures == 0 ? $"Listo: {places.Count} lugares." : $"Terminado con {failures} errores de {places.Count} lugares.");
return failures == 0 ? 0 : 1;

static string? FindRepoRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "LocalBusinessDirectory.slnx")))
        {
            return dir.FullName;
        }
    }

    return null;
}

namespace LocalBusinessDirectory.Tools.PlaceContent
{
    internal sealed record CliOptions(string AdminEmail, string? DataPath, string? Only, bool SkipPhotos, string Environment)
    {
        public static CliOptions? Parse(string[] args)
        {
            string? admin = null, data = null, only = null, environment = "Development";
            var skipPhotos = false;
            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--admin" when i + 1 < args.Length: admin = args[++i]; break;
                    case "--datos" when i + 1 < args.Length: data = args[++i]; break;
                    case "--solo" when i + 1 < args.Length: only = args[++i]; break;
                    case "--entorno" when i + 1 < args.Length: environment = args[++i]; break;
                    case "--sin-fotos": skipPhotos = true; break;
                    default: return null;
                }
            }

            return admin is null ? null : new CliOptions(admin, data, only, skipPhotos, environment);
        }
    }

    internal sealed class ContentFile
    {
        public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() },
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public string DepartmentCode { get; set; } = string.Empty;
        public string MunicipalityCode { get; set; } = string.Empty;
        public List<PlaceContent> Places { get; set; } = [];
    }

    internal sealed class PlaceContent
    {
        public string Name { get; set; } = string.Empty;
        public PlaceType Type { get; set; } = PlaceType.Landmark;

        /// <summary>Slugs de categoría: la primera es la principal, el resto secundarias (máximo 3).</summary>
        public List<string> Categories { get; set; } = [];

        public string ShortDescription { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Address { get; set; } = string.Empty;
        public string? Neighborhood { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string? Website { get; set; }
        public string? History { get; set; }
        public string? VisitorInfo { get; set; }
        public string? Admission { get; set; }
        public string? SuggestedDuration { get; set; }
        public string? BestTimeToVisit { get; set; }
        public string? Accessibility { get; set; }
        public List<string> Features { get; set; } = [];
        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public GalleryLayout? Layout { get; set; }
        public List<PhotoContent> Photos { get; set; } = [];
    }

    internal sealed class PhotoContent
    {
        /// <summary>Archivo de Wikimedia Commons ("File:…").</summary>
        public string File { get; set; } = string.Empty;
        public string? Caption { get; set; }
    }
}
