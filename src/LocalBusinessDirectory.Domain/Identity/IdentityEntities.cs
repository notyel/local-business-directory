using LocalBusinessDirectory.Domain.Common;

namespace LocalBusinessDirectory.Domain.Identity;

public enum UserStatus
{
    Active = 1,
    Blocked = 2,
    Deleted = 3
}

public class User : Entity, IAuditable
{
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public DateTime? EmailVerifiedAt { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    public string SecurityStamp { get; set; } = NewSecurityStamp();
    public int FailedLoginCount { get; set; }
    public int LockoutCount { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public PasswordCredential? Password { get; set; }
    public ICollection<ExternalLogin> ExternalLogins { get; set; } = new List<ExternalLogin>();
    public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();
    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();

    public bool IsEmailVerified => EmailVerifiedAt is not null;

    public bool IsLockedOut(DateTime utcNow) => LockoutEnd is not null && LockoutEnd > utcNow;

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    public static string NewSecurityStamp() => Convert.ToHexString(Guid.NewGuid().ToByteArray());

    public void RotateSecurityStamp() => SecurityStamp = NewSecurityStamp();

    /// <summary>Registra un fallo de autenticación y aplica el bloqueo progresivo.</summary>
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

    public void RegisterSuccessfulLogin(DateTime utcNow)
    {
        FailedLoginCount = 0;
        LockoutCount = 0;
        LockoutEnd = null;
        LastLoginAt = utcNow;
    }
}

public class PasswordCredential
{
    public Guid UserId { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public User User { get; set; } = null!;
}

public class ExternalLogin : Entity
{
    public Guid UserId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string ProviderKey { get; set; } = string.Empty;
    public string? ProviderEmail { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public User User { get; set; } = null!;
}

public class UserSession : Entity
{
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public bool IsPersistent { get; set; }
    public string AuthMethod { get; set; } = "Password";
    public User User { get; set; } = null!;

    public bool IsActive(DateTime utcNow) => RevokedAt is null && ExpiresAt > utcNow;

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

public enum TokenPurpose
{
    EmailVerification = 1,
    PasswordReset = 2
}

public class UserToken : Entity
{
    public Guid UserId { get; set; }
    public TokenPurpose Purpose { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? ConsumedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public User User { get; set; } = null!;

    public bool IsUsable(DateTime utcNow) => ConsumedAt is null && ExpiresAt > utcNow;
}

public static class RoleNames
{
    public const string Admin = "Admin";
}

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class UserRole
{
    public Guid UserId { get; set; }
    public int RoleId { get; set; }
    public User User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

public class LoginAttempt
{
    public long Id { get; set; }
    public string NormalizedEmail { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public string? IpAddress { get; set; }
    public bool Succeeded { get; set; }
    public string? FailureReason { get; set; }
    public DateTime OccurredAt { get; set; }
}

public class AuditLog
{
    public long Id { get; set; }
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime OccurredAt { get; set; }
}
