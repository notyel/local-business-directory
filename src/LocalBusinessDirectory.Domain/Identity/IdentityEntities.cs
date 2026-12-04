using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Identity;

/// <summary>Estado de un usuario.</summary>
public enum UserStatus
{
    /// <summary>Activo.</summary>
    Active = 1,

    /// <summary>Bloqueado.</summary>
    Blocked = 2,

    /// <summary>Eliminado.</summary>
    Deleted = 3
}

/// <summary>Usuario de la aplicación.</summary>
public class User : Entity, IAuditable
{
    /// <summary>Correo electrónico.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Correo normalizado.</summary>
    public string NormalizedEmail { get; set; } = string.Empty;

    /// <summary>Nombre para mostrar.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Momento de verificación del correo (UTC).</summary>
    public DateTime? EmailVerifiedAt { get; set; }

    /// <summary>Estado.</summary>
    public UserStatus Status { get; set; } = UserStatus.Active;

    /// <summary>Sello que invalida las sesiones al cambiar.</summary>
    public string SecurityStamp { get; set; } = NewSecurityStamp();

    /// <summary>Intentos fallidos seguidos.</summary>
    public int FailedLoginCount { get; set; }

    /// <summary>Bloqueos acumulados.</summary>
    public int LockoutCount { get; set; }

    /// <summary>Fin del bloqueo (UTC).</summary>
    public DateTime? LockoutEnd { get; set; }

    /// <summary>Último inicio de sesión (UTC).</summary>
    public DateTime? LastLoginAt { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTime UpdatedAt { get; set; }

    /// <summary>Contraseña.</summary>
    public PasswordCredential? Password { get; set; }

    /// <summary>Cuentas externas vinculadas.</summary>
    public ICollection<ExternalLogin> ExternalLogins { get; set; } = new List<ExternalLogin>();

    /// <summary>Roles.</summary>
    public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();

    /// <summary>Sesiones.</summary>
    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();

    /// <summary>Si el correo está verificado.</summary>
    public bool IsEmailVerified => EmailVerifiedAt is not null;

    /// <summary>Indica si la cuenta está bloqueada temporalmente.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public bool IsLockedOut(DateTime utcNow) => LockoutEnd is not null && LockoutEnd > utcNow;

    /// <summary>Normaliza un correo para compararlo.</summary>
    /// <param name="email">Correo electrónico.</param>
    /// <returns>El texto resultante.</returns>
    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    /// <summary>Genera un sello de seguridad.</summary>
    /// <returns>El texto resultante.</returns>
    public static string NewSecurityStamp() => Convert.ToHexString(Guid.NewGuid().ToByteArray());

    /// <summary>Cambia el sello de seguridad.</summary>
    public void RotateSecurityStamp() => SecurityStamp = NewSecurityStamp();

    /// <summary>Registra un fallo de autenticación y aplica el bloqueo progresivo.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="maxAttempts">Máximo de intentos.</param>
    /// <param name="baseLockout">Duración del primer bloqueo.</param>
    /// <param name="maxLockout">Duración máxima del bloqueo.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public bool RegisterFailedLogin(DateTime utcNow, int maxAttempts, TimeSpan baseLockout, TimeSpan maxLockout)
    {
        FailedLoginCount++;
        if (FailedLoginCount < maxAttempts)
        {
            return false;
        }

        var multiplier = Math.Pow(2, Math.Min(LockoutCount, 10));
        var duration = TimeSpan.FromTicks((long)Math.Min(baseLockout.Ticks * multiplier, maxLockout.Ticks));
        LockoutEnd = utcNow.Add(duration);
        LockoutCount++;
        FailedLoginCount = 0;
        return true;
    }

    /// <summary>Registra un inicio de sesión correcto.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    public void RegisterSuccessfulLogin(DateTime utcNow)
    {
        FailedLoginCount = 0;
        LockoutCount = 0;
        LockoutEnd = null;
        LastLoginAt = utcNow;
    }
}

/// <summary>Contraseña de un usuario.</summary>
public class PasswordCredential
{
    /// <summary>Identificador del usuario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Hash de la contraseña.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Última actualización (UTC).</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>Usuario.</summary>
    public User User { get; set; } = null!;
}

/// <summary>Cuenta externa vinculada a un usuario.</summary>
public class ExternalLogin : Entity
{
    /// <summary>Identificador del usuario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Proveedor.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>Identificador del usuario en el proveedor.</summary>
    public string ProviderKey { get; set; } = string.Empty;

    /// <summary>Correo informado por el proveedor.</summary>
    public string? ProviderEmail { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Último uso (UTC).</summary>
    public DateTime? LastUsedAt { get; set; }

    /// <summary>Usuario.</summary>
    public User User { get; set; } = null!;
}

/// <summary>Sesión de un usuario.</summary>
public class UserSession : Entity
{
    /// <summary>Identificador del usuario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Última actividad (UTC).</summary>
    public DateTime LastSeenAt { get; set; }

    /// <summary>Momento de vencimiento (UTC).</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Momento de la revocación (UTC).</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>Motivo de la revocación.</summary>
    public string? RevokedReason { get; set; }

    /// <summary>Dirección IP.</summary>
    public string? IpAddress { get; set; }

    /// <summary>Navegador del usuario.</summary>
    public string? UserAgent { get; set; }

    /// <summary>Si la sesión se mantiene al cerrar el navegador.</summary>
    public bool IsPersistent { get; set; }

    /// <summary>Método de autenticación.</summary>
    public string AuthMethod { get; set; } = "Password";

    /// <summary>Usuario.</summary>
    public User User { get; set; } = null!;

    /// <summary>Indica si la sesión está vigente.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public bool IsActive(DateTime utcNow) => RevokedAt is null && ExpiresAt > utcNow;

    /// <summary>Revoca la sesión.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="reason">Motivo.</param>
    public void Revoke(DateTime utcNow, string reason)
    {
        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = utcNow;
        RevokedReason = reason;
    }
}

/// <summary>Uso de un token.</summary>
public enum TokenPurpose
{
    /// <summary>Verificación de correo.</summary>
    EmailVerification = 1,

    /// <summary>Restablecer contraseña.</summary>
    PasswordReset = 2
}

/// <summary>Token de un solo uso enviado por correo.</summary>
public class UserToken : Entity
{
    /// <summary>Identificador del usuario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Uso.</summary>
    public TokenPurpose Purpose { get; set; }

    /// <summary>Hash del token.</summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Momento de vencimiento (UTC).</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Momento en que se usó.</summary>
    public DateTime? ConsumedAt { get; set; }

    /// <summary>Momento de creación (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Usuario.</summary>
    public User User { get; set; } = null!;

    /// <summary>Indica si el token se puede usar.</summary>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    public bool IsUsable(DateTime utcNow) => ConsumedAt is null && ExpiresAt > utcNow;
}

/// <summary>Nombres de los roles.</summary>
public static class RoleNames
{
    /// <summary>Administrador.</summary>
    public const string Admin = "Admin";
}

/// <summary>Rol de usuario.</summary>
public class Role
{
    /// <summary>Identificador.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;
}

/// <summary>Rol asignado a un usuario.</summary>
public class UserRole
{
    /// <summary>Identificador del usuario.</summary>
    public Guid UserId { get; set; }

    /// <summary>Identificador del rol.</summary>
    public int RoleId { get; set; }

    /// <summary>Usuario.</summary>
    public User User { get; set; } = null!;

    /// <summary>Rol.</summary>
    public Role Role { get; set; } = null!;
}

/// <summary>Intento de inicio de sesión.</summary>
public class LoginAttempt
{
    /// <summary>Identificador.</summary>
    public long Id { get; set; }

    /// <summary>Correo normalizado.</summary>
    public string NormalizedEmail { get; set; } = string.Empty;

    /// <summary>Identificador del usuario.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Dirección IP.</summary>
    public string? IpAddress { get; set; }

    /// <summary>Si la operación terminó bien.</summary>
    public bool Succeeded { get; set; }

    /// <summary>Motivo del fallo.</summary>
    public string? FailureReason { get; set; }

    /// <summary>Momento en que ocurrió (UTC).</summary>
    public DateTime OccurredAt { get; set; }
}

/// <summary>Registro de auditoría de una acción.</summary>
public class AuditLog
{
    /// <summary>Identificador.</summary>
    public long Id { get; set; }

    /// <summary>Identificador del usuario.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Acción.</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Tipo de entidad.</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>Identificador de la entidad.</summary>
    public string? EntityId { get; set; }

    /// <summary>Detalle.</summary>
    public string? Details { get; set; }

    /// <summary>Dirección IP.</summary>
    public string? IpAddress { get; set; }

    /// <summary>Momento en que ocurrió (UTC).</summary>
    public DateTime OccurredAt { get; set; }
}
