using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LocalBusinessDirectory.Infrastructure.Persistence;

/// <summary>Fábrica usada por las herramientas de EF Core (migraciones). La cadena se toma de LBD_CONNECTION_STRING.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    /// <inheritdoc />
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("LBD_CONNECTION_STRING")
                               ?? "Host=localhost;Port=5433;Database=lbd_design;Username=postgres";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, o => { o.UseNetTopologySuite(); o.MigrationsHistoryTable("__ef_migrations_history"); })
            .UseSnakeCaseNamingConvention()
            .Options;
        return new AppDbContext(options);
    }
}
