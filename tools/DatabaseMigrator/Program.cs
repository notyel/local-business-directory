// Deja la base lista para las migraciones de datos: esquema (EF Core) y semillas (DIVIPOLA, categorías, planes).
// Uso: ConnectionStrings__Default=… dotnet run --project tools/DatabaseMigrator [-- --dry-run]
using LocalBusinessDirectory.Application;
using LocalBusinessDirectory.Infrastructure;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var dryRun = args.Contains("--dry-run");
// Solo variables de entorno: así no puede apuntar por accidente a la base de los user-secrets.
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ConnectionStrings__Default")))
{
    Console.Error.WriteLine("Falta la variable de entorno ConnectionStrings__Default.");
    return 2;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [] });
builder.Configuration.Sources.Clear();
builder.Configuration.AddEnvironmentVariables();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
// No se arranca el host (ni sus servicios en segundo plano): solo se usan el contexto y la semilla.
builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = false, ValidateScopes = false }));
using var host = builder.Build();

await using var scope = host.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
Console.WriteLine(pending.Count == 0 ? "Esquema al día." : $"Migraciones de esquema pendientes: {pending.Count}");
pending.ForEach(m => Console.WriteLine($"  > {m}"));
if (dryRun)
{
    return 0;
}

db.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
await db.Database.MigrateAsync();
await scope.ServiceProvider.GetRequiredService<IDatabaseSeeder>().SeedAsync();
Console.WriteLine("Esquema y semillas aplicados.");
return 0;
