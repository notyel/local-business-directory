namespace LocalBusinessDirectory.Infrastructure.Persistence;

/// <summary>Tareas de base de datos que se ejecutan al arrancar.</summary>
public sealed class DatabaseOptions
{
    /// <summary>Sección de configuración.</summary>
    public const string SectionName = "Database";

    /// <summary>Aplica las migraciones pendientes al arrancar.</summary>
    public bool MigrateOnStartup { get; set; }

    /// <summary>Carga los datos de referencia al arrancar.</summary>
    public bool SeedOnStartup { get; set; } = true;

    /// <summary>Carga además los lugares de interés de ejemplo.</summary>
    public bool SeedSamplePlaces { get; set; }
}
