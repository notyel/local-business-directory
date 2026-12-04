using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Identity;

/// <summary>Persistencia de usuarios.</summary>
public interface IUserRepository : IRepository<User>
{
    /// <summary>Busca un usuario por identificador.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Busca un usuario por correo normalizado.</summary>
    /// <param name="normalizedEmail">Correo normalizado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<User?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    /// <summary>Busca un usuario con sus datos relacionados.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<User?> FindWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Indica si el correo está registrado.</summary>
    /// <param name="normalizedEmail">Correo normalizado.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns><c>true</c> si se cumple la condición; en otro caso, <c>false</c>.</returns>
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    /// <summary>Roles de un usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<string>> GetRoleNamesAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene un rol y lo crea si no existe.</summary>
    /// <param name="name">Nombre.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="Role"/>).</returns>
    Task<Role> GetOrCreateRoleAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Usuarios activos con un rol.</summary>
    /// <param name="roleName">Nombre del rol.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> CountActiveUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default);

    /// <summary>Busca usuarios.</summary>
    /// <param name="query">Consulta.</param>
    /// <param name="status">Estado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<AdminUserRow>> SearchAsync(string? query, UserStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Agrega una contraseña.</summary>
    /// <param name="credential">Contraseña del usuario.</param>
    void AddCredential(PasswordCredential credential);

    /// <summary>Elimina la contraseña.</summary>
    /// <param name="credential">Contraseña del usuario.</param>
    void RemoveCredential(PasswordCredential credential);

    /// <summary>Asigna un rol.</summary>
    /// <param name="userRole">Rol asignado.</param>
    void AddUserRole(UserRole userRole);

    /// <summary>Quita un rol.</summary>
    /// <param name="userRole">Rol asignado.</param>
    void RemoveUserRole(UserRole userRole);
}

/// <summary>Persistencia de sesiones.</summary>
public interface ISessionRepository : IRepository<UserSession>
{
    /// <summary>Busca una sesión con su usuario.</summary>
    /// <param name="sessionId">Identificador de la sesión.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<UserSession?> FindWithUserAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Sesiones vigentes de un usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<UserSession>> ListActiveAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Elimina las sesiones vencidas.</summary>
    /// <param name="olderThanUtc">Fecha límite (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> DeleteExpiredAsync(DateTime olderThanUtc, CancellationToken cancellationToken = default);
}

/// <summary>Persistencia de tokens de un solo uso.</summary>
public interface ITokenRepository : IRepository<UserToken>
{
    /// <summary>Busca un token por su hash.</summary>
    /// <param name="tokenHash">Hash del token.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<UserToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>Tokens sin usar de un usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="purpose">Uso del token.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<UserToken>> ListPendingAsync(Guid userId, TokenPurpose purpose, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Elimina los tokens vencidos o usados.</summary>
    /// <param name="olderThanUtc">Fecha límite (UTC).</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> DeleteStaleAsync(DateTime olderThanUtc, CancellationToken cancellationToken = default);
}

/// <summary>Persistencia de cuentas externas.</summary>
public interface IExternalLoginRepository : IRepository<ExternalLogin>
{
    /// <summary>Busca el registro solicitado.</summary>
    /// <param name="provider">Proveedor externo.</param>
    /// <param name="providerKey">Identificador del usuario en el proveedor.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<ExternalLogin?> FindAsync(string provider, string providerKey, CancellationToken cancellationToken = default);

    /// <summary>Cuentas externas de un usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<ExternalLogin>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>Persistencia de intentos de inicio de sesión.</summary>
public interface ILoginAttemptRepository : IRepository<LoginAttempt>;

/// <summary>Fila del listado administrativo de usuarios.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Email">Correo electrónico.</param>
/// <param name="DisplayName">Nombre para mostrar.</param>
/// <param name="Status">Estado.</param>
/// <param name="EmailVerified">Si el correo está verificado.</param>
/// <param name="IsAdmin">Si es administrador.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="LastLoginAt">Último inicio de sesión (UTC).</param>
/// <param name="BusinessCount">Total de negocios.</param>
public sealed record AdminUserRow(Guid Id, string Email, string DisplayName, UserStatus Status, bool EmailVerified, bool IsAdmin, DateTime CreatedAt, DateTime? LastLoginAt, int BusinessCount);

/// <summary>Usuario autenticado con su sesión de servidor recién creada.</summary>
/// <param name="UserId">Identificador del usuario.</param>
/// <param name="SessionId">Identificador de la sesión.</param>
/// <param name="DisplayName">Nombre para mostrar.</param>
/// <param name="Email">Correo electrónico.</param>
/// <param name="EmailVerified">Si el correo está verificado.</param>
/// <param name="Roles">Roles.</param>
/// <param name="SecurityStamp">Sello que invalida las sesiones al cambiar.</param>
/// <param name="IsPersistent">Si la sesión se mantiene al cerrar el navegador.</param>
/// <param name="ExpiresAt">Momento de vencimiento (UTC).</param>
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
/// <param name="UserId">Identificador del usuario.</param>
/// <param name="SessionId">Identificador de la sesión.</param>
/// <param name="DisplayName">Nombre para mostrar.</param>
/// <param name="Email">Correo electrónico.</param>
/// <param name="EmailVerified">Si el correo está verificado.</param>
/// <param name="Roles">Roles.</param>
/// <param name="SecurityStamp">Sello que invalida las sesiones al cambiar.</param>
public sealed record SessionPrincipal(
    Guid UserId,
    Guid SessionId,
    string DisplayName,
    string Email,
    bool EmailVerified,
    IReadOnlyList<string> Roles,
    string SecurityStamp);

/// <summary>Datos del registro de un usuario.</summary>
public sealed class RegisterInput
{
    /// <summary>Nombre para mostrar.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaTuNombre))]
    [StringLength(80, MinimumLength = 2, ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ElNombreDebeTenerEntre2Y80))]
    [Display(Name = "Nombre")]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Correo electrónico.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaTuCorreo))]
    [EmailAddress(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.CorreoInvalido))]
    [StringLength(254)]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Contraseña.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaUnaContrasena))]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Confirmación de la contraseña.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ConfirmaLaContrasena))]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LasContrasenasNoCoinciden))]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;

    /// <summary>Si acepta los términos y la política de datos.</summary>
    [Range(typeof(bool), "true", "true", ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.DebesAceptarLosTerminosYLaPoliticaDe))]
    public bool AcceptTerms { get; set; }
}

/// <summary>Datos del inicio de sesión.</summary>
public sealed class LoginInput
{
    /// <summary>Correo electrónico.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaTuCorreo))]
    [EmailAddress(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.CorreoInvalido))]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Contraseña.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaTuContrasena))]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Si se mantiene la sesión.</summary>
    [Display(Name = "Recordarme")]
    public bool RememberMe { get; set; }
}

/// <summary>Identidad devuelta por un proveedor externo.</summary>
/// <param name="Provider">Proveedor.</param>
/// <param name="ProviderKey">Identificador del usuario en el proveedor.</param>
/// <param name="Email">Correo electrónico.</param>
/// <param name="EmailVerified">Si el correo está verificado.</param>
/// <param name="DisplayName">Nombre para mostrar.</param>
public sealed record ExternalIdentity(string Provider, string ProviderKey, string? Email, bool EmailVerified, string? DisplayName);

/// <summary>Estado del inicio de sesión externo.</summary>
public enum ExternalSignInStatus
{
    /// <summary>Sesión iniciada.</summary>
    SignedIn = 1,

    /// <summary>El correo ya existe: hay que ingresar con contraseña y vincular.</summary>
    RequiresLocalLogin = 2,

    /// <summary>La cuenta está bloqueada.</summary>
    Blocked = 3
}

/// <summary>Resultado del inicio de sesión externo.</summary>
/// <param name="Status">Estado.</param>
/// <param name="User">Usuario.</param>
/// <param name="Email">Correo electrónico.</param>
/// <param name="IsNewUser">Si el usuario es nuevo.</param>
public sealed record ExternalSignInResult(ExternalSignInStatus Status, AuthenticatedUser? User, string? Email, bool IsNewUser);

/// <summary>Sesión abierta de un usuario.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
/// <param name="LastSeenAt">Última actividad (UTC).</param>
/// <param name="IpAddress">Dirección IP.</param>
/// <param name="UserAgent">Navegador del usuario.</param>
/// <param name="AuthMethod">Método de autenticación.</param>
/// <param name="IsCurrent">Si es la sesión actual.</param>
public sealed record ActiveSessionDto(Guid Id, DateTime CreatedAt, DateTime LastSeenAt, string? IpAddress, string? UserAgent, string AuthMethod, bool IsCurrent);

/// <summary>Perfil del usuario.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Email">Correo electrónico.</param>
/// <param name="DisplayName">Nombre para mostrar.</param>
/// <param name="EmailVerified">Si el correo está verificado.</param>
/// <param name="HasPassword">Si tiene contraseña.</param>
/// <param name="LinkedProviders">Proveedores vinculados.</param>
/// <param name="CreatedAt">Momento de creación (UTC).</param>
public sealed record ProfileDto(Guid Id, string Email, string DisplayName, bool EmailVerified, bool HasPassword, IReadOnlyList<string> LinkedProviders, DateTime CreatedAt);

/// <summary>Datos para cambiar la contraseña.</summary>
public sealed class ChangePasswordInput
{
    /// <summary>Contraseña actual.</summary>
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string? CurrentPassword { get; set; }

    /// <summary>Contraseña nueva.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaLaNuevaContrasena))]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    /// <summary>Confirmación de la contraseña.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ConfirmaLaNuevaContrasena))]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LasContrasenasNoCoinciden))]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Datos para restablecer la contraseña.</summary>
public sealed class ResetPasswordInput
{
    /// <summary>Token.</summary>
    [Required]
    public string Token { get; set; } = string.Empty;

    /// <summary>Contraseña nueva.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.IngresaLaNuevaContrasena))]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    /// <summary>Confirmación de la contraseña.</summary>
    [Required(ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.ConfirmaLaNuevaContrasena))]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessageResourceType = typeof(ErrorMessages), ErrorMessageResourceName = nameof(ErrorMessages.LasContrasenasNoCoinciden))]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Configuración de seguridad de las cuentas.</summary>
public sealed class SecurityOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Security";

    /// <summary>Intentos fallidos antes del bloqueo.</summary>
    [Range(1, 100)]
    public int MaxFailedLogins { get; set; } = 5;

    /// <summary>Minutos del primer bloqueo.</summary>
    [Range(1, 1440)]
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>Horas máximas de bloqueo.</summary>
    [Range(1, 720)]
    public int MaxLockoutHours { get; set; } = 24;

    /// <summary>Horas de una sesión.</summary>
    [Range(1, 720)]
    public int SessionHours { get; set; } = 8;

    /// <summary>Días de una sesión persistente.</summary>
    [Range(1, 365)]
    public int PersistentSessionDays { get; set; } = 30;

    /// <summary>Segundos que se guarda en caché la validación de la sesión.</summary>
    [Range(0, 3600)]
    public int SessionValidationCacheSeconds { get; set; } = 30;

    /// <summary>Iteraciones del hash de contraseñas.</summary>
    [Range(100_000, 10_000_000)]
    public int PasswordHashIterations { get; set; } = 210_000;

    /// <summary>Peticiones por minuto y por IP permitidas en los formularios de acceso.</summary>
    [Range(1, 1_000_000)]
    public int AuthRequestsPerMinute { get; set; } = 10;

    /// <summary>Escrituras por minuto y por IP permitidas en el resto de formularios.</summary>
    [Range(1, 1_000_000)]
    public int WritesPerMinute { get; set; } = 30;
}

/// <summary>Configuración inicial de administradores.</summary>
public sealed class BootstrapOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string SectionName = "Bootstrap";

    /// <summary>Correos que reciben el rol de administrador.</summary>
    public List<string> AdminEmails { get; set; } = [];
}
