using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Identity;

/// <summary>Registro, inicio de sesión y sesiones.</summary>
public interface IAuthService
{
    /// <summary>Registra un usuario.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="context">Contexto de la petición.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>AuthenticatedUser</c>).</returns>
    Task<Result<AuthenticatedUser>> RegisterAsync(RegisterInput input, RequestContext context, CancellationToken cancellationToken = default);

    /// <summary>Inicia sesión con contraseña.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="context">Contexto de la petición.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>AuthenticatedUser</c>).</returns>
    Task<Result<AuthenticatedUser>> PasswordSignInAsync(LoginInput input, RequestContext context, CancellationToken cancellationToken = default);

    /// <summary>Abre una sesión.</summary>
    /// <param name="user">Usuario.</param>
    /// <param name="persistent">Si la sesión es persistente.</param>
    /// <param name="authMethod">Método de autenticación.</param>
    /// <param name="context">Contexto de la petición.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los datos solicitados (<see cref="AuthenticatedUser"/>).</returns>
    Task<AuthenticatedUser> CreateSessionAsync(User user, bool persistent, string authMethod, RequestContext context, CancellationToken cancellationToken = default);

    /// <summary>Comprueba que una sesión siga vigente.</summary>
    /// <param name="sessionId">Identificador de la sesión.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="securityStamp">Sello de seguridad.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<SessionPrincipal?> ValidateSessionAsync(Guid sessionId, Guid userId, string securityStamp, CancellationToken cancellationToken = default);

    /// <summary>Cierra una sesión.</summary>
    /// <param name="sessionId">Identificador de la sesión.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task SignOutAsync(Guid sessionId, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IAuthService"/>.</summary>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="sessions">Dependencia <see cref="ISessionRepository"/>.</param>
/// <param name="loginAttempts">Dependencia <see cref="ILoginAttemptRepository"/>.</param>
/// <param name="passwords">Dependencia <see cref="IPasswordService"/>.</param>
/// <param name="recovery">Dependencia <see cref="IAccountRecoveryService"/>.</param>
/// <param name="sessionCache">Dependencia <see cref="ISessionCache"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
/// <param name="securityOptions">Opciones <see cref="SecurityOptions"/>.</param>
/// <param name="logger">Registro de eventos.</param>
public sealed class AuthService(
    IUserRepository users,
    ISessionRepository sessions,
    ILoginAttemptRepository loginAttempts,
    IPasswordService passwords,
    IAccountRecoveryService recovery,
    ISessionCache sessionCache,
    IUnitOfWork unitOfWork,
    IClock clock,
    IOptions<SecurityOptions> securityOptions,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly ISessionRepository _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
    private readonly ILoginAttemptRepository _loginAttempts = loginAttempts ?? throw new ArgumentNullException(nameof(loginAttempts));
    private readonly IPasswordService _passwords = passwords ?? throw new ArgumentNullException(nameof(passwords));
    private readonly IAccountRecoveryService _recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));
    private readonly ISessionCache _sessionCache = sessionCache ?? throw new ArgumentNullException(nameof(sessionCache));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    private readonly ILogger<AuthService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>Mensaje de credenciales incorrectas.</summary>
    public const string InvalidCredentialsMessage = "Correo o contraseña incorrectos.";

    /// <summary>Mensaje de cuenta bloqueada temporalmente.</summary>
    public const string LockedOutMessage = "Demasiados intentos fallidos. Intenta de nuevo más tarde o restablece tu contraseña.";

    /// <summary>Mensaje de cuenta bloqueada.</summary>
    public const string BlockedMessage = "Tu cuenta está suspendida. Contacta al administrador.";

    private readonly SecurityOptions _options = (securityOptions ?? throw new ArgumentNullException(nameof(securityOptions))).Value;

    /// <inheritdoc />
    public async Task<Result<AuthenticatedUser>> RegisterAsync(RegisterInput input, RequestContext context, CancellationToken cancellationToken = default)
    {
        var errors = new ValidationErrors();
        var email = input.Email?.Trim() ?? string.Empty;
        var displayName = input.DisplayName?.Trim() ?? string.Empty;
        errors.AddIf(!EmailQueue.IsValidAddress(email), nameof(RegisterInput.Email), ErrorMessages.CorreoInvalido);
        errors.AddIf(displayName.Length is < 2 or > 80, nameof(RegisterInput.DisplayName), ErrorMessages.ElNombreDebeTenerEntre2Y80);
        foreach (var message in PasswordPolicy.Validate(input.Password, email))
        {
            errors.Add(nameof(RegisterInput.Password), message);
        }

        errors.AddIf(input.Password != input.ConfirmPassword, nameof(RegisterInput.ConfirmPassword), ErrorMessages.LasContrasenasNoCoinciden);
        errors.AddIf(!input.AcceptTerms, nameof(RegisterInput.AcceptTerms), ErrorMessages.DebesAceptarLosTerminosYLaPoliticaDe);
        if (errors.HasErrors)
        {
            return Result<AuthenticatedUser>.Invalid(errors.Items);
        }

        var normalized = User.NormalizeEmail(email);
        if (await _users.EmailExistsAsync(normalized, cancellationToken).ConfigureAwait(false))
        {
            return Result<AuthenticatedUser>.Invalid(ErrorMessages.YaExisteUnaCuentaConEsteCorreoInicia, nameof(RegisterInput.Email));
        }

        var now = _clock.UtcNow;
        var user = new User
        {
            Email = email,
            NormalizedEmail = normalized,
            DisplayName = displayName,
            LastLoginAt = now
        };
        _users.Add(user);
        _users.AddCredential(new PasswordCredential { UserId = user.Id, User = user, PasswordHash = _passwords.Hash(user, input.Password), UpdatedAt = now });
        _recovery.QueueEmailVerification(user);
        _loginAttempts.Add(new LoginAttempt { NormalizedEmail = normalized, UserId = user.Id, IpAddress = context.IpAddress, Succeeded = true, OccurredAt = now, FailureReason = "Registration" });

        AuthenticatedUser authenticated;
        try
        {
            authenticated = await CreateSessionAsync(user, persistent: false, "Password", context, cancellationToken).ConfigureAwait(false);
        }
        catch (UniqueConstraintException)
        {
            // Dos registros simultáneos con el mismo correo: el índice único decide y el segundo recibe el mismo
            // mensaje que si la cuenta ya existiera.
            return Result<AuthenticatedUser>.Invalid(ErrorMessages.YaExisteUnaCuentaConEsteCorreoInicia, nameof(RegisterInput.Email));
        }

        _logger.LogInformation(LogMessages.UsuarioRegistrado, user.Id);
        return Result.Success(authenticated);
    }

    /// <inheritdoc />
    public async Task<Result<AuthenticatedUser>> PasswordSignInAsync(LoginInput input, RequestContext context, CancellationToken cancellationToken = default)
    {
        var normalized = User.NormalizeEmail(input.Email ?? string.Empty);
        var now = _clock.UtcNow;
        var user = await _users.FindByNormalizedEmailAsync(normalized, cancellationToken).ConfigureAwait(false);

        if (user is null || user.Status == UserStatus.Deleted || user.Password is null)
        {
            _passwords.SimulateVerification(input.Password ?? string.Empty);
            await RecordAttemptAsync(normalized, user?.Id, context, false, user is null ? "UnknownUser" : "NoPassword", cancellationToken).ConfigureAwait(false);
            return Result<AuthenticatedUser>.Invalid(InvalidCredentialsMessage);
        }

        if (user.IsLockedOut(now))
        {
            await RecordAttemptAsync(normalized, user.Id, context, false, "LockedOut", cancellationToken).ConfigureAwait(false);
            return Result<AuthenticatedUser>.Invalid(LockedOutMessage);
        }

        var check = _passwords.Verify(user, user.Password.PasswordHash, input.Password ?? string.Empty);
        if (check == PasswordCheck.Failed)
        {
            var locked = user.RegisterFailedLogin(now, _options.MaxFailedLogins, TimeSpan.FromMinutes(_options.LockoutMinutes), TimeSpan.FromHours(_options.MaxLockoutHours));
            await RecordAttemptAsync(normalized, user.Id, context, false, locked ? "BadPasswordLocked" : "BadPassword", cancellationToken).ConfigureAwait(false);
            if (locked)
            {
                _logger.LogWarning(LogMessages.CuentaBloqueadaTemporalmentePorIntentosFallidos, user.Id);
            }

            return Result<AuthenticatedUser>.Invalid(locked ? LockedOutMessage : InvalidCredentialsMessage);
        }

        if (user.Status == UserStatus.Blocked)
        {
            await RecordAttemptAsync(normalized, user.Id, context, false, "Blocked", cancellationToken).ConfigureAwait(false);
            return Result<AuthenticatedUser>.Invalid(BlockedMessage);
        }

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.Password.PasswordHash = _passwords.Hash(user, input.Password!);
            user.Password.UpdatedAt = now;
        }

        user.RegisterSuccessfulLogin(now);
        _loginAttempts.Add(new LoginAttempt { NormalizedEmail = normalized, UserId = user.Id, IpAddress = context.IpAddress, Succeeded = true, OccurredAt = now });
        var authenticated = await CreateSessionAsync(user, input.RememberMe, "Password", context, cancellationToken).ConfigureAwait(false);
        return Result.Success(authenticated);
    }

    /// <inheritdoc />
    public async Task<AuthenticatedUser> CreateSessionAsync(User user, bool persistent, string authMethod, RequestContext context, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var session = new UserSession
        {
            UserId = user.Id,
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = now + SessionLifetime(persistent),
            IsPersistent = persistent,
            AuthMethod = authMethod,
            IpAddress = Truncate(context.IpAddress, 64),
            UserAgent = Truncate(context.UserAgent, 512)
        };
        _sessions.Add(session);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var roles = await _users.GetRoleNamesAsync(user.Id, cancellationToken).ConfigureAwait(false);
        return new AuthenticatedUser(user.Id, session.Id, user.DisplayName, user.Email, user.IsEmailVerified, roles, user.SecurityStamp, persistent, session.ExpiresAt);
    }

    /// <inheritdoc />
    public async Task<SessionPrincipal?> ValidateSessionAsync(Guid sessionId, Guid userId, string securityStamp, CancellationToken cancellationToken = default)
    {
        if (_sessionCache.TryGet(sessionId, out var cached) && cached is not null)
        {
            return cached.UserId == userId && cached.SecurityStamp == securityStamp ? cached : null;
        }

        var now = _clock.UtcNow;
        var session = await _sessions.FindWithUserAsync(sessionId, cancellationToken).ConfigureAwait(false);
        if (session is null || session.UserId != userId || !session.IsActive(now) ||
            session.User.Status != UserStatus.Active || session.User.SecurityStamp != securityStamp)
        {
            return null;
        }

        // Renovación deslizante de la sesión de servidor (como máximo cada 5 minutos).
        if (now - session.LastSeenAt > TimeSpan.FromMinutes(5))
        {
            session.LastSeenAt = now;
            session.ExpiresAt = now + SessionLifetime(session.IsPersistent);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        var roles = await _users.GetRoleNamesAsync(userId, cancellationToken).ConfigureAwait(false);
        var principal = new SessionPrincipal(userId, sessionId, session.User.DisplayName, session.User.Email, session.User.IsEmailVerified, roles, session.User.SecurityStamp);
        _sessionCache.Set(principal);
        return principal;
    }

    /// <inheritdoc />
    public async Task SignOutAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await _sessions.FindWithUserAsync(sessionId, cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            return;
        }

        session.Revoke(_clock.UtcNow, "SignOut");
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(session.UserId);
    }

    private TimeSpan SessionLifetime(bool persistent) =>
        persistent ? TimeSpan.FromDays(_options.PersistentSessionDays) : TimeSpan.FromHours(_options.SessionHours);

    private async Task RecordAttemptAsync(string normalizedEmail, Guid? userId, RequestContext context, bool succeeded, string reason, CancellationToken cancellationToken)
    {
        _loginAttempts.Add(new LoginAttempt
        {
            NormalizedEmail = Truncate(normalizedEmail, 254) ?? string.Empty,
            UserId = userId,
            IpAddress = Truncate(context.IpAddress, 64),
            Succeeded = succeeded,
            FailureReason = reason,
            OccurredAt = _clock.UtcNow
        });
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string? Truncate(string? value, int max) => value is null ? null : value.Length <= max ? value : value[..max];
}
