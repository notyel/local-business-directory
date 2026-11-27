using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Identity;

public interface IUserRepository : IRepository<User>
{
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<User?> FindWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetRoleNamesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Role> GetOrCreateRoleAsync(string name, CancellationToken cancellationToken = default);
    Task<int> CountActiveUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminUserRow>> SearchAsync(string? query, UserStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    void AddCredential(PasswordCredential credential);
    void RemoveCredential(PasswordCredential credential);
    void AddUserRole(UserRole userRole);
    void RemoveUserRole(UserRole userRole);
}

public interface ISessionRepository : IRepository<UserSession>
{
    Task<UserSession?> FindWithUserAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserSession>> ListActiveAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<int> DeleteExpiredAsync(DateTime olderThanUtc, CancellationToken cancellationToken = default);
}

public interface ITokenRepository : IRepository<UserToken>
{
    Task<UserToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserToken>> ListPendingAsync(Guid userId, TokenPurpose purpose, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<int> DeleteStaleAsync(DateTime olderThanUtc, CancellationToken cancellationToken = default);
}

public interface IExternalLoginRepository : IRepository<ExternalLogin>
{
    Task<ExternalLogin?> FindAsync(string provider, string providerKey, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExternalLogin>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface ILoginAttemptRepository : IRepository<LoginAttempt>;

public sealed record AdminUserRow(Guid Id, string Email, string DisplayName, UserStatus Status, bool EmailVerified, bool IsAdmin, DateTime CreatedAt, DateTime? LastLoginAt, int BusinessCount);

/// <summary>Usuario autenticado con su sesión de servidor recién creada.</summary>
public sealed record AuthenticatedUser(
    Guid UserId,
    Guid SessionId,
    string DisplayName,
    string Email,
    bool EmailVerified,
    IReadOnlyList<string> Roles,
    string SecurityStamp,
    bool IsPersistent,
    DateTime ExpiresAt);

/// <summary>Datos vigentes de una sesión válida, usados para reconstruir los claims.</summary>
public sealed record SessionPrincipal(
    Guid UserId,
    Guid SessionId,
    string DisplayName,
    string Email,
    bool EmailVerified,
    IReadOnlyList<string> Roles,
    string SecurityStamp);

public sealed class RegisterInput
{
    [Required(ErrorMessage = "Ingresa tu nombre.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 80 caracteres.")]
    [Display(Name = "Nombre")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa tu correo.")]
    [EmailAddress(ErrorMessage = "Correo inválido.")]
    [StringLength(254)]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa una contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Debes aceptar los términos y la política de datos.")]
    public bool AcceptTerms { get; set; }
}

public sealed class LoginInput
{
    [Required(ErrorMessage = "Ingresa tu correo.")]
    [EmailAddress(ErrorMessage = "Correo inválido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa tu contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Recordarme")]
    public bool RememberMe { get; set; }
}

public sealed record ExternalIdentity(string Provider, string ProviderKey, string? Email, bool EmailVerified, string? DisplayName);

public enum ExternalSignInStatus
{
    SignedIn = 1,
    RequiresLocalLogin = 2,
    Blocked = 3
}

public sealed record ExternalSignInResult(ExternalSignInStatus Status, AuthenticatedUser? User, string? Email, bool IsNewUser);

public sealed record ActiveSessionDto(Guid Id, DateTime CreatedAt, DateTime LastSeenAt, string? IpAddress, string? UserAgent, string AuthMethod, bool IsCurrent);

public sealed record ProfileDto(Guid Id, string Email, string DisplayName, bool EmailVerified, bool HasPassword, IReadOnlyList<string> LinkedProviders, DateTime CreatedAt);

public sealed class ChangePasswordInput
{
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string? CurrentPassword { get; set; }

    [Required(ErrorMessage = "Ingresa la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class ResetPasswordInput
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    public int MaxFailedLogins { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public int MaxLockoutHours { get; set; } = 24;
    public int SessionHours { get; set; } = 8;
    public int PersistentSessionDays { get; set; } = 30;
    public int SessionValidationCacheSeconds { get; set; } = 30;
    public int PasswordHashIterations { get; set; } = 210_000;
}

public sealed class BootstrapOptions
{
    public const string SectionName = "Bootstrap";

    public List<string> AdminEmails { get; set; } = [];
}
