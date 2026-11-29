using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Identity;

public interface IAuthService
{
    Task<Result<AuthenticatedUser>> RegisterAsync(RegisterInput input, RequestContext context, CancellationToken cancellationToken = default);
    Task<Result<AuthenticatedUser>> PasswordSignInAsync(LoginInput input, RequestContext context, CancellationToken cancellationToken = default);
    Task<AuthenticatedUser> CreateSessionAsync(User user, bool persistent, string authMethod, RequestContext context, CancellationToken cancellationToken = default);
    Task<SessionPrincipal?> ValidateSessionAsync(Guid sessionId, Guid userId, string securityStamp, CancellationToken cancellationToken = default);
    Task SignOutAsync(Guid sessionId, CancellationToken cancellationToken = default);
}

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
    public const string InvalidCredentialsMessage = "Correo o contraseña incorrectos.";
    public const string LockedOutMessage = "Demasiados intentos fallidos. Intenta de nuevo más tarde o restablece tu contraseña.";
    public const string BlockedMessage = "Tu cuenta está suspendida. Contacta al administrador.";

    private readonly SecurityOptions _options = securityOptions.Value;

    public async Task<Result<AuthenticatedUser>> RegisterAsync(RegisterInput input, RequestContext context, CancellationToken cancellationToken = default)
    {
        var errors = new ValidationErrors();
        var email = input.Email?.Trim() ?? string.Empty;
        var displayName = input.DisplayName?.Trim() ?? string.Empty;
        errors.AddIf(!EmailQueue.IsValidAddress(email), nameof(RegisterInput.Email), "Correo inválido.");
        errors.AddIf(displayName.Length is < 2 or > 80, nameof(RegisterInput.DisplayName), "El nombre debe tener entre 2 y 80 caracteres.");
        foreach (var message in PasswordPolicy.Validate(input.Password, email))
        {
            errors.Add(nameof(RegisterInput.Password), message);
        }

        errors.AddIf(input.Password != input.ConfirmPassword, nameof(RegisterInput.ConfirmPassword), "Las contraseñas no coinciden.");
        errors.AddIf(!input.AcceptTerms, nameof(RegisterInput.AcceptTerms), "Debes aceptar los términos y la política de datos.");
        if (errors.HasErrors)
        {
            return Result<AuthenticatedUser>.Invalid(errors.Items);
        }

        var normalized = User.NormalizeEmail(email);
        if (await users.EmailExistsAsync(normalized, cancellationToken))
        {
            return Result<AuthenticatedUser>.Invalid("Ya existe una cuenta con este correo. Inicia sesión o recupera tu contraseña.", nameof(RegisterInput.Email));
        }

        var now = clock.UtcNow;
        var user = new User
        {
            Email = email,
            NormalizedEmail = normalized,
            DisplayName = displayName,
            LastLoginAt = now
        };
        users.Add(user);
        users.AddCredential(new PasswordCredential { UserId = user.Id, User = user, PasswordHash = passwords.Hash(user, input.Password), UpdatedAt = now });
        recovery.QueueEmailVerification(user);
        loginAttempts.Add(new LoginAttempt { NormalizedEmail = normalized, UserId = user.Id, IpAddress = context.IpAddress, Succeeded = true, OccurredAt = now, FailureReason = "Registration" });

        AuthenticatedUser authenticated;
        try
        {
            authenticated = await CreateSessionAsync(user, persistent: false, "Password", context, cancellationToken);
        }
        catch (UniqueConstraintException)
        {
            // Dos registros simultáneos con el mismo correo: el índice único decide y el segundo recibe el mismo
            // mensaje que si la cuenta ya existiera.
            return Result<AuthenticatedUser>.Invalid("Ya existe una cuenta con este correo. Inicia sesión o recupera tu contraseña.", nameof(RegisterInput.Email));
        }

        logger.LogInformation("Usuario {UserId} registrado.", user.Id);
        return Result.Success(authenticated);
    }

    public async Task<Result<AuthenticatedUser>> PasswordSignInAsync(LoginInput input, RequestContext context, CancellationToken cancellationToken = default)
    {
        var normalized = User.NormalizeEmail(input.Email ?? string.Empty);
        var now = clock.UtcNow;
        var user = await users.FindByNormalizedEmailAsync(normalized, cancellationToken);

        if (user is null || user.Status == UserStatus.Deleted || user.Password is null)
        {
            passwords.SimulateVerification(input.Password ?? string.Empty);
            await RecordAttemptAsync(normalized, user?.Id, context, false, user is null ? "UnknownUser" : "NoPassword", cancellationToken);
            return Result<AuthenticatedUser>.Invalid(InvalidCredentialsMessage);
        }

        if (user.IsLockedOut(now))
        {
            await RecordAttemptAsync(normalized, user.Id, context, false, "LockedOut", cancellationToken);
            return Result<AuthenticatedUser>.Invalid(LockedOutMessage);
        }

        var check = passwords.Verify(user, user.Password.PasswordHash, input.Password ?? string.Empty);
        if (check == PasswordCheck.Failed)
        {
            var locked = user.RegisterFailedLogin(now, _options.MaxFailedLogins, TimeSpan.FromMinutes(_options.LockoutMinutes), TimeSpan.FromHours(_options.MaxLockoutHours));
            await RecordAttemptAsync(normalized, user.Id, context, false, locked ? "BadPasswordLocked" : "BadPassword", cancellationToken);
            if (locked)
            {
                logger.LogWarning("Cuenta {UserId} bloqueada temporalmente por intentos fallidos.", user.Id);
            }

            return Result<AuthenticatedUser>.Invalid(locked ? LockedOutMessage : InvalidCredentialsMessage);
        }

        if (user.Status == UserStatus.Blocked)
        {
            await RecordAttemptAsync(normalized, user.Id, context, false, "Blocked", cancellationToken);
            return Result<AuthenticatedUser>.Invalid(BlockedMessage);
        }

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.Password.PasswordHash = passwords.Hash(user, input.Password!);
            user.Password.UpdatedAt = now;
        }

        user.RegisterSuccessfulLogin(now);
        loginAttempts.Add(new LoginAttempt { NormalizedEmail = normalized, UserId = user.Id, IpAddress = context.IpAddress, Succeeded = true, OccurredAt = now });
        var authenticated = await CreateSessionAsync(user, input.RememberMe, "Password", context, cancellationToken);
        return Result.Success(authenticated);
    }

    public async Task<AuthenticatedUser> CreateSessionAsync(User user, bool persistent, string authMethod, RequestContext context, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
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
        sessions.Add(session);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var roles = await users.GetRoleNamesAsync(user.Id, cancellationToken);
        return new AuthenticatedUser(user.Id, session.Id, user.DisplayName, user.Email, user.IsEmailVerified, roles, user.SecurityStamp, persistent, session.ExpiresAt);
    }

    public async Task<SessionPrincipal?> ValidateSessionAsync(Guid sessionId, Guid userId, string securityStamp, CancellationToken cancellationToken = default)
    {
        if (sessionCache.TryGet(sessionId, out var cached) && cached is not null)
        {
            return cached.UserId == userId && cached.SecurityStamp == securityStamp ? cached : null;
        }

        var now = clock.UtcNow;
        var session = await sessions.FindWithUserAsync(sessionId, cancellationToken);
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
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var roles = await users.GetRoleNamesAsync(userId, cancellationToken);
        var principal = new SessionPrincipal(userId, sessionId, session.User.DisplayName, session.User.Email, session.User.IsEmailVerified, roles, session.User.SecurityStamp);
        sessionCache.Set(principal);
        return principal;
    }

    public async Task SignOutAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await sessions.FindWithUserAsync(sessionId, cancellationToken);
        if (session is null)
        {
            return;
        }

        session.Revoke(clock.UtcNow, "SignOut");
        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(session.UserId);
    }

    private TimeSpan SessionLifetime(bool persistent) =>
        persistent ? TimeSpan.FromDays(_options.PersistentSessionDays) : TimeSpan.FromHours(_options.SessionHours);

    private async Task RecordAttemptAsync(string normalizedEmail, Guid? userId, RequestContext context, bool succeeded, string reason, CancellationToken cancellationToken)
    {
        loginAttempts.Add(new LoginAttempt
        {
            NormalizedEmail = Truncate(normalizedEmail, 254) ?? string.Empty,
            UserId = userId,
            IpAddress = Truncate(context.IpAddress, 64),
            Succeeded = succeeded,
            FailureReason = reason,
            OccurredAt = clock.UtcNow
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string? Truncate(string? value, int max) => value is null ? null : value.Length <= max ? value : value[..max];
}
