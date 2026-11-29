using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.Application.Common;

public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public static class ClockExtensions
{
    public static DateTime ColombiaNow(this IClock clock) => OpeningHours.ToColombiaTime(clock.UtcNow);
}

public interface IUnitOfWork
{
    /// <summary>Confirma los cambios. Lanza <see cref="UniqueConstraintException"/> si otra operación concurrente ganó la carrera.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// El registro cambió (o se eliminó) desde que se leyó: otra petición concurrente lo modificó primero.
/// Se detecta con el token de concurrencia optimista (<c>xmin</c> de PostgreSQL) o porque la fila ya no existe.
/// </summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("Otra operación modificó el registro al mismo tiempo.", innerException);

/// <summary>Otra operación guardó antes un registro con la misma clave única (carrera entre peticiones concurrentes).</summary>
public sealed class UniqueConstraintException(string? constraintName, Exception innerException)
    : Exception($"Se violó la restricción única '{constraintName}'.", innerException)
{
    public string? ConstraintName { get; } = constraintName;
}

/// <summary>Información de la petición relevante para auditoría y seguridad.</summary>
public sealed record RequestContext(string? IpAddress, string? UserAgent)
{
    public static RequestContext Empty { get; } = new(null, null);
}

/// <summary>Usuario que ejecuta una operación.</summary>
public sealed record Actor(Guid UserId, bool IsAdmin, string? IpAddress = null);

/// <summary>Construcción de URLs absolutas para correos (implementado en Web).</summary>
public interface IAppUrls
{
    string Home();
    string VerifyEmail(string token);
    string ResetPassword(string token);
    string BusinessPage(string slug);
    string ManageBusiness(Guid businessId);
    string Billing();
}

/// <summary>Almacenamiento de archivos públicos.</summary>
public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
    string GetPublicUrl(string key);
}

public static class StoragePaths
{
    public static string? Url(IFileStorage storage, string? key) => key is null ? null : storage.GetPublicUrl(key);
}
