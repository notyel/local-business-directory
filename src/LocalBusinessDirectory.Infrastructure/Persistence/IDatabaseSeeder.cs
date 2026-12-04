namespace LocalBusinessDirectory.Infrastructure.Persistence;

/// <summary>Carga los datos de referencia que necesita la aplicación.</summary>
public interface IDatabaseSeeder
{
    /// <summary>Crea o actualiza geografía, categorías, planes y ofertas. Es idempotente.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando los datos están guardados.</returns>
    Task SeedAsync(CancellationToken cancellationToken = default);

    /// <summary>Crea los lugares de interés de ejemplo (solo para desarrollo). Es idempotente.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando los lugares están guardados.</returns>
    Task SeedSamplePlacesAsync(CancellationToken cancellationToken = default);
}
