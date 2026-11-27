using System.Security.Cryptography;
using System.Text;
using Npgsql;

namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Valida la configuración obligatoria al arrancar y, solo en Desarrollo, completa los valores faltantes
/// a partir del clúster PostgreSQL local (.tools) para que la aplicación arranque sin secretos manuales.
/// </summary>
public static class StartupConfiguration
{
    public const string ConnectionKey = "ConnectionStrings:Default";
    public const string VisitorHashKey = "Analytics:VisitorHashKey";

    public static void Apply(WebApplicationBuilder builder)
    {
        var configuration = builder.Configuration;
        var isDevelopment = builder.Environment.IsDevelopment();
        var overrides = new Dictionary<string, string?>();

        if (string.IsNullOrWhiteSpace(configuration[ConnectionKey]) && isDevelopment &&
            LocalDevelopmentConnection(builder.Environment.ContentRootPath) is { } local)
        {
            overrides[ConnectionKey] = local;
            Console.WriteLine("[config] ConnectionStrings:Default no está configurada: se usa el clúster local de .tools (puerto 5433).");
        }

        if (string.IsNullOrWhiteSpace(configuration[VisitorHashKey]) && isDevelopment)
        {
            // Clave estable por máquina y carpeta, solo para Desarrollo.
            var seed = $"{Environment.MachineName}|{builder.Environment.ContentRootPath}|lbd-dev-visitor";
            overrides[VisitorHashKey] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(seed)));
        }

        if (overrides.Count > 0)
        {
            configuration.AddInMemoryCollection(overrides);
        }

        var connection = configuration[ConnectionKey];
        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException(
                "Falta la cadena de conexión 'ConnectionStrings:Default'. Configúrala con " +
                "'dotnet user-secrets --project src/LocalBusinessDirectory.Web set \"ConnectionStrings:Default\" \"Host=...;Port=...;Database=...;Username=...;Password=...\"' " +
                "o con la variable de entorno ConnectionStrings__Default. Ver docs/development/setup.md.");
        }

        try
        {
            if (string.IsNullOrWhiteSpace(new NpgsqlConnectionStringBuilder(connection).Host))
            {
                throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:Default' no indica el servidor (Host).");
            }
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException($"La cadena de conexión 'ConnectionStrings:Default' no es válida: {ex.Message}", ex);
        }

        if (string.IsNullOrWhiteSpace(configuration[VisitorHashKey]))
        {
            throw new InvalidOperationException("Falta 'Analytics:VisitorHashKey' (clave secreta para anonimizar visitantes). Ver docs/development/setup.md.");
        }
    }

    /// <summary>Busca .tools/pgpass.txt subiendo desde la raíz del contenido.</summary>
    private static string? LocalDevelopmentConnection(string contentRoot)
    {
        for (var directory = new DirectoryInfo(contentRoot); directory is not null; directory = directory.Parent)
        {
            var passwordFile = Path.Combine(directory.FullName, ".tools", "pgpass.txt");
            if (File.Exists(passwordFile))
            {
                return new NpgsqlConnectionStringBuilder
                {
                    Host = "localhost",
                    Port = 5433,
                    Database = "lbd_dev",
                    Username = "postgres",
                    Password = File.ReadAllText(passwordFile).Trim()
                }.ConnectionString;
            }
        }

        return null;
    }
}
