using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Identity;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Identity;

/// <summary>Verificación de correo y recuperación de contraseña.</summary>
public interface IAccountRecoveryService
{
    /// <summary>Crea un token de verificación y encola el correo (se confirma con la unidad de trabajo del llamador).</summary>
    /// <param name="user">Usuario.</param>
    void QueueEmailVerification(User user);

    /// <summary>Reenvía el correo de verificación.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ResendVerificationAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Verifica el correo con el token recibido.</summary>
    /// <param name="token">Token.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> VerifyEmailAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Envía el enlace para restablecer la contraseña, si la cuenta existe.</summary>
    /// <param name="email">Correo electrónico.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Comprueba si el enlace sigue vigente.</summary>
    /// <param name="token">Token.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ValidateResetTokenAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Cambia la contraseña con un enlace válido.</summary>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ResetPasswordAsync(ResetPasswordInput input, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IAccountRecoveryService"/>.</summary>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="tokens">Dependencia <see cref="ITokenRepository"/>.</param>
/// <param name="sessions">Dependencia <see cref="ISessionRepository"/>.</param>
/// <param name="passwords">Dependencia <see cref="IPasswordService"/>.</param>
/// <param name="emailQueue">Dependencia <see cref="IEmailQueue"/>.</param>
/// <param name="urls">Dependencia <see cref="IAppUrls"/>.</param>
/// <param name="sessionCache">Dependencia <see cref="ISessionCache"/>.</param>
/// <param name="adminBootstrap">Dependencia <see cref="IAdminBootstrapService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class AccountRecoveryService(
    IUserRepository users,
    ITokenRepository tokens,
    ISessionRepository sessions,
    IPasswordService passwords,
    IEmailQueue emailQueue,
    IAppUrls urls,
    ISessionCache sessionCache,
    IAdminBootstrapService adminBootstrap,
    IUnitOfWork unitOfWork,
    IClock clock) : IAccountRecoveryService
{
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly ITokenRepository _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
    private readonly ISessionRepository _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
    private readonly IPasswordService _passwords = passwords ?? throw new ArgumentNullException(nameof(passwords));
    private readonly IEmailQueue _emailQueue = emailQueue ?? throw new ArgumentNullException(nameof(emailQueue));
    private readonly IAppUrls _urls = urls ?? throw new ArgumentNullException(nameof(urls));
    private readonly ISessionCache _sessionCache = sessionCache ?? throw new ArgumentNullException(nameof(sessionCache));
    private readonly IAdminBootstrapService _adminBootstrap = adminBootstrap ?? throw new ArgumentNullException(nameof(adminBootstrap));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <summary>Mensaje de enlace inválido o vencido.</summary>
    public const string InvalidLinkMessage = "El enlace es inválido o ya venció. Solicita uno nuevo.";

    /// <summary>Vigencia del enlace de verificación.</summary>
    public static readonly TimeSpan VerificationLifetime = TimeSpan.FromHours(24);

    /// <summary>Vigencia del enlace para restablecer.</summary>
    public static readonly TimeSpan ResetLifetime = TimeSpan.FromHours(1);

    /// <inheritdoc />
    public void QueueEmailVerification(User user)
    {
        var raw = AddToken(user.Id, TokenPurpose.EmailVerification, VerificationLifetime);
        _emailQueue.Enqueue(user.Email, EmailTemplates.VerifyEmail(user.DisplayName, _urls.VerifyEmail(raw)));
    }

    /// <inheritdoc />
    public async Task<Result> ResendVerificationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status != UserStatus.Active)
        {
            return Result.NotFound();
        }

        if (user.IsEmailVerified)
        {
            return Result.Invalid(ErrorMessages.TuCorreoYaEstaVerificado);
        }

        await InvalidatePendingAsync(user.Id, TokenPurpose.EmailVerification, cancellationToken).ConfigureAwait(false);
        QueueEmailVerification(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> VerifyEmailAsync(string token, CancellationToken cancellationToken = default)
    {
        var stored = await FindUsableAsync(token, TokenPurpose.EmailVerification, cancellationToken).ConfigureAwait(false);
        if (stored is null)
        {
            return Result.Invalid(InvalidLinkMessage);
        }

        var user = await _users.FindByIdAsync(stored.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.Invalid(InvalidLinkMessage);
        }

        var now = _clock.UtcNow;
        stored.ConsumedAt = now;
        user.EmailVerifiedAt ??= now;
        await _adminBootstrap.ApplyAsync(user, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(user.Id);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default)
    {
        if (!EmailQueue.IsValidAddress(email))
        {
            return;
        }

        var user = await _users.FindByNormalizedEmailAsync(User.NormalizeEmail(email), cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return;
        }

        await InvalidatePendingAsync(user.Id, TokenPurpose.PasswordReset, cancellationToken).ConfigureAwait(false);
        var raw = AddToken(user.Id, TokenPurpose.PasswordReset, ResetLifetime);
        _emailQueue.Enqueue(user.Email, EmailTemplates.PasswordReset(user.DisplayName, _urls.ResetPassword(raw)));
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Result> ValidateResetTokenAsync(string token, CancellationToken cancellationToken = default) =>
        await FindUsableAsync(token, TokenPurpose.PasswordReset, cancellationToken).ConfigureAwait(false) is null
            ? Result.Invalid(InvalidLinkMessage)
            : Result.Success();

    /// <inheritdoc />
    public async Task<Result> ResetPasswordAsync(ResetPasswordInput input, CancellationToken cancellationToken = default)
    {
        var stored = await FindUsableAsync(input.Token, TokenPurpose.PasswordReset, cancellationToken).ConfigureAwait(false);
        if (stored is null)
        {
            return Result.Invalid(InvalidLinkMessage);
        }

        var user = await _users.FindWithDetailsAsync(stored.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.Invalid(InvalidLinkMessage);
        }

        var errors = new ValidationErrors();
        foreach (var message in PasswordPolicy.Validate(input.NewPassword, user.Email))
        {
            errors.Add(nameof(ResetPasswordInput.NewPassword), message);
        }

        errors.AddIf(input.NewPassword != input.ConfirmPassword, nameof(ResetPasswordInput.ConfirmPassword), ErrorMessages.LasContrasenasNoCoinciden);
        if (errors.HasErrors)
        {
            return errors.ToResult();
        }

        var now = _clock.UtcNow;
        SetPassword(_users, _passwords, user, input.NewPassword, now);
        user.RotateSecurityStamp();
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        user.EmailVerifiedAt ??= now; // Quien usa el enlace demuestra el control del correo.
        stored.ConsumedAt = now;
        foreach (var session in await _sessions.ListActiveAsync(user.Id, now, cancellationToken).ConfigureAwait(false))
        {
            session.Revoke(now, "PasswordReset");
        }

        _emailQueue.Enqueue(user.Email, EmailTemplates.PasswordChanged(user.DisplayName));
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(user.Id);
        return Result.Success();
    }

    internal static void SetPassword(IUserRepository users, IPasswordService passwords, User user, string password, DateTime now)
    {
        if (user.Password is null)
        {
            var credential = new PasswordCredential { UserId = user.Id, User = user, PasswordHash = passwords.Hash(user, password), UpdatedAt = now };
            users.AddCredential(credential);
            user.Password = credential;
        }
        else
        {
            user.Password.PasswordHash = passwords.Hash(user, password);
            user.Password.UpdatedAt = now;
        }
    }

    private string AddToken(Guid userId, TokenPurpose purpose, TimeSpan lifetime)
    {
        var raw = SecureTokens.Generate();
        var now = _clock.UtcNow;
        _tokens.Add(new UserToken
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = SecureTokens.Hash(raw),
            CreatedAt = now,
            ExpiresAt = now + lifetime
        });
        return raw;
    }

    private async Task InvalidatePendingAsync(Guid userId, TokenPurpose purpose, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        foreach (var token in await _tokens.ListPendingAsync(userId, purpose, now, cancellationToken).ConfigureAwait(false))
        {
            token.ConsumedAt = now;
        }
    }

    private async Task<UserToken?> FindUsableAsync(string? token, TokenPurpose purpose, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 128)
        {
            return null;
        }

        var stored = await _tokens.FindByHashAsync(SecureTokens.Hash(token), cancellationToken).ConfigureAwait(false);
        return stored is not null && stored.Purpose == purpose && stored.IsUsable(_clock.UtcNow) ? stored : null;
    }
}

/// <summary>Otorga el rol Admin a los correos configurados en <see cref="BootstrapOptions"/> cuando están verificados.</summary>
public interface IAdminBootstrapService
{
    /// <summary>Asigna el rol al usuario si está configurado.</summary>
    /// <param name="user">Usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task ApplyAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>Asigna el rol a todos los administradores configurados.</summary>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task ApplyAllAsync(CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IAdminBootstrapService"/>.</summary>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="options">Opciones.</param>
public sealed class AdminBootstrapService(IUserRepository users, IUnitOfWork unitOfWork, IOptions<BootstrapOptions> options) : IAdminBootstrapService
{
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IOptions<BootstrapOptions> _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc />
    public async Task ApplyAsync(User user, CancellationToken cancellationToken = default)
    {
        var configured = _options.Value.AdminEmails.Select(User.NormalizeEmail).ToHashSet();
        if (!user.IsEmailVerified || user.Status != UserStatus.Active || !configured.Contains(user.NormalizedEmail))
        {
            return;
        }

        var roles = await _users.GetRoleNamesAsync(user.Id, cancellationToken).ConfigureAwait(false);
        if (roles.Contains(RoleNames.Admin))
        {
            return;
        }

        var role = await _users.GetOrCreateRoleAsync(RoleNames.Admin, cancellationToken).ConfigureAwait(false);
        _users.AddUserRole(new UserRole { UserId = user.Id, RoleId = role.Id, Role = role });
    }

    /// <inheritdoc />
    public async Task ApplyAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (var email in _options.Value.AdminEmails.Where(e => !string.IsNullOrWhiteSpace(e)))
        {
            var user = await _users.FindByNormalizedEmailAsync(User.NormalizeEmail(email), cancellationToken).ConfigureAwait(false);
            if (user is not null)
            {
                await ApplyAsync(user, cancellationToken).ConfigureAwait(false);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
