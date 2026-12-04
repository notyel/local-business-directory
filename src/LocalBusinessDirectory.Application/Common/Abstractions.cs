using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Application.Common;

/// <summary>Reloj de la aplicación.</summary>
public interface IClock
{
    /// <summary>Hora actual en UTC (siempre <see cref="DateTimeKind.Utc"/>).</summary>
    DateTime UtcNow { get; }
}

/// <summary>Reloj del sistema.</summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTime UtcNow => DateTime.UtcNow;
}

/// <summary>Extensiones del reloj.</summary>
public static class ClockExtensions
{
    /// <summary>Hora actual en Colombia.</summary>
    /// <param name="clock">Reloj.</param>
    /// <returns>El valor calculado.</returns>
    public static DateTime ColombiaNow(this IClock clock) => ColombiaTime.FromUtc(clock.UtcNow);

    /// <summary>Fecha actual en Colombia.</summary>
    /// <param name="clock">Reloj.</param>
    /// <returns>El valor calculado.</returns>
    public static DateOnly ColombiaToday(this IClock clock) => ColombiaTime.DateOf(clock.UtcNow);
}

/// <summary>Unidad de trabajo de un caso de uso.</summary>
public interface IUnitOfWork
{
    /// <summary>Confirma los cambios. Lanza <see cref="UniqueConstraintException"/> si otra operación concurrente ganó la carrera.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// El registro cambió (o se eliminó) desde que se leyó: otra petición concurrente lo modificó primero.
/// Se detecta con el token de concurrencia optimista (<c>xmin</c> de PostgreSQL) o porque la fila ya no existe.
/// </summary>
/// <param name="innerException">Excepción original.</param>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("Otra operación modificó el registro al mismo tiempo.", innerException);

/// <summary>Otra operación guardó antes un registro con la misma clave única (carrera entre peticiones concurrentes).</summary>
/// <param name="constraintName">Nombre de la restricción.</param>
/// <param name="innerException">Excepción original.</param>
public sealed class UniqueConstraintException(string? constraintName, Exception innerException)
    : Exception($"Se violó la restricción única '{constraintName}'.", innerException)
{
    /// <summary>Nombre de la restricción.</summary>
    public string? ConstraintName { get; } = constraintName;
}

/// <summary>Información de la petición relevante para auditoría y seguridad.</summary>
/// <param name="IpAddress">Dirección IP.</param>
/// <param name="UserAgent">Navegador del usuario.</param>
public sealed record RequestContext(string? IpAddress, string? UserAgent)
{
    /// <summary>Valor vacío.</summary>
    public static RequestContext Empty { get; } = new(null, null);
}

/// <summary>Usuario que ejecuta una operación.</summary>
/// <param name="UserId">Identificador del usuario.</param>
/// <param name="IsAdmin">Si es administrador.</param>
/// <param name="IpAddress">Dirección IP.</param>
public sealed record Actor(Guid UserId, bool IsAdmin, string? IpAddress = null);

/// <summary>Construcción de URLs absolutas para correos (implementado en Web).</summary>
public interface IAppUrls
{
    /// <summary>Página de inicio.</summary>
    /// <returns>El texto resultante.</returns>
    string Home();

    /// <summary>Enlace para verificar el correo.</summary>
    /// <param name="token">Token.</param>
    /// <returns>El texto resultante.</returns>
    string VerifyEmail(string token);

    /// <summary>Enlace para restablecer la contraseña.</summary>
    /// <param name="token">Token.</param>
    /// <returns>El texto resultante.</returns>
    string ResetPassword(string token);

    /// <summary>Ficha pública de un negocio.</summary>
    /// <param name="slug">Slug.</param>
    /// <returns>El texto resultante.</returns>
    string BusinessPage(string slug);

    /// <summary>Página de gestión de un negocio.</summary>
    /// <param name="businessId">Identificador del negocio.</param>
    /// <returns>El texto resultante.</returns>
    string ManageBusiness(Guid businessId);

    /// <summary>Página de pagos del usuario.</summary>
    /// <returns>El texto resultante.</returns>
    string Billing();
}

/// <summary>Almacenamiento de archivos públicos.</summary>
public interface IFileStorage
{
    /// <summary>Guarda un archivo.</summary>
    /// <param name="content">Contenido.</param>
    /// <param name="folder">Carpeta.</param>
    /// <param name="extension">Extensión del archivo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Clave del archivo guardado.</returns>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);

    /// <summary>Elimina un archivo.</summary>
    /// <param name="key">Clave.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Dirección pública de un archivo.</summary>
    /// <param name="key">Clave.</param>
    /// <returns>El texto resultante.</returns>
    string GetPublicUrl(string key);
}

/// <summary>Direcciones públicas de los archivos.</summary>
public static class StoragePaths
{
    /// <summary>Dirección pública de un archivo, si existe.</summary>
    /// <param name="storage">Almacenamiento de archivos.</param>
    /// <param name="key">Clave.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    public static string? Url(IFileStorage storage, string? key) => key is null ? null : storage.GetPublicUrl(key);
}
