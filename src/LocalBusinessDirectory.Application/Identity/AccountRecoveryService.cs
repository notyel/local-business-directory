using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Identity;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.Application.Identity;

public interface IAccountRecoveryService
{
    /// <summary>Crea un token de verificación y encola el correo (se confirma con la unidad de trabajo del llamador).</summary>
    void QueueEmailVerification(User user);

    Task<Result> ResendVerificationAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result> VerifyEmailAsync(string token, CancellationToken cancellationToken = default);
    Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default);
    Task<Result> ValidateResetTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<Result> ResetPasswordAsync(ResetPasswordInput input, CancellationToken cancellationToken = default);
}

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
    public const string InvalidLinkMessage = "El enlace es inválido o ya venció. Solicita uno nuevo.";
    public static readonly TimeSpan VerificationLifetime = TimeSpan.FromHours(24);
    public static readonly TimeSpan ResetLifetime = TimeSpan.FromHours(1);

    public void QueueEmailVerification(User user)
    {
        var raw = AddToken(user.Id, TokenPurpose.EmailVerification, VerificationLifetime);
        emailQueue.Enqueue(user.Email, EmailTemplates.VerifyEmail(user.DisplayName, urls.VerifyEmail(raw)));
    }

    public async Task<Result> ResendVerificationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null || user.Status != UserStatus.Active)
        {
            return Result.NotFound();
        }

        if (user.IsEmailVerified)
        {
            return Result.Invalid("Tu correo ya está verificado.");
        }

        await InvalidatePendingAsync(user.Id, TokenPurpose.EmailVerification, cancellationToken);
        QueueEmailVerification(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> VerifyEmailAsync(string token, CancellationToken cancellationToken = default)
    {
        var stored = await FindUsableAsync(token, TokenPurpose.EmailVerification, cancellationToken);
        if (stored is null)
        {
            return Result.Invalid(InvalidLinkMessage);
        }

        var user = await users.FindByIdAsync(stored.UserId, cancellationToken);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.Invalid(InvalidLinkMessage);
        }

        var now = clock.UtcNow;
        stored.ConsumedAt = now;
        user.EmailVerifiedAt ??= now;
        await adminBootstrap.ApplyAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(user.Id);
        return Result.Success();
    }

    public async Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default)
    {
        if (!EmailQueue.IsValidAddress(email))
        {
            return;
        }

        var user = await users.FindByNormalizedEmailAsync(User.NormalizeEmail(email), cancellationToken);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return;
        }

        await InvalidatePendingAsync(user.Id, TokenPurpose.PasswordReset, cancellationToken);
        var raw = AddToken(user.Id, TokenPurpose.PasswordReset, ResetLifetime);
        emailQueue.Enqueue(user.Email, EmailTemplates.PasswordReset(user.DisplayName, urls.ResetPassword(raw)));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> ValidateResetTokenAsync(string token, CancellationToken cancellationToken = default) =>
        await FindUsableAsync(token, TokenPurpose.PasswordReset, cancellationToken) is null
            ? Result.Invalid(InvalidLinkMessage)
            : Result.Success();

    public async Task<Result> ResetPasswordAsync(ResetPasswordInput input, CancellationToken cancellationToken = default)
    {
        var stored = await FindUsableAsync(input.Token, TokenPurpose.PasswordReset, cancellationToken);
        if (stored is null)
        {
            return Result.Invalid(InvalidLinkMessage);
        }

        var user = await users.FindWithDetailsAsync(stored.UserId, cancellationToken);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.Invalid(InvalidLinkMessage);
        }

        var errors = new ValidationErrors();
        foreach (var message in PasswordPolicy.Validate(input.NewPassword, user.Email))
        {
            errors.Add(nameof(ResetPasswordInput.NewPassword), message);
        }

        errors.AddIf(input.NewPassword != input.ConfirmPassword, nameof(ResetPasswordInput.ConfirmPassword), "Las contraseñas no coinciden.");
        if (errors.HasErrors)
        {
            return errors.ToResult();
        }

        var now = clock.UtcNow;
        SetPassword(users, passwords, user, input.NewPassword, now);
        user.RotateSecurityStamp();
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        user.EmailVerifiedAt ??= now; // Quien usa el enlace demuestra el control del correo.
        stored.ConsumedAt = now;
        foreach (var session in await sessions.ListActiveAsync(user.Id, now, cancellationToken))
        {
            session.Revoke(now, "PasswordReset");
        }

        emailQueue.Enqueue(user.Email, EmailTemplates.PasswordChanged(user.DisplayName));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(user.Id);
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
        var now = clock.UtcNow;
        tokens.Add(new UserToken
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
        var now = clock.UtcNow;
        foreach (var token in await tokens.ListPendingAsync(userId, purpose, now, cancellationToken))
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

        var stored = await tokens.FindByHashAsync(SecureTokens.Hash(token), cancellationToken);
        return stored is not null && stored.Purpose == purpose && stored.IsUsable(clock.UtcNow) ? stored : null;
    }
}

/// <summary>Otorga el rol Admin a los correos configurados en <see cref="BootstrapOptions"/> cuando están verificados.</summary>
public interface IAdminBootstrapService
{
    Task ApplyAsync(User user, CancellationToken cancellationToken = default);
    Task ApplyAllAsync(CancellationToken cancellationToken = default);
}

public sealed class AdminBootstrapService(IUserRepository users, IUnitOfWork unitOfWork, IOptions<BootstrapOptions> options) : IAdminBootstrapService
{
    public async Task ApplyAsync(User user, CancellationToken cancellationToken = default)
    {
        var configured = options.Value.AdminEmails.Select(User.NormalizeEmail).ToHashSet();
        if (!user.IsEmailVerified || user.Status != UserStatus.Active || !configured.Contains(user.NormalizedEmail))
        {
            return;
        }

        var roles = await users.GetRoleNamesAsync(user.Id, cancellationToken);
        if (roles.Contains(RoleNames.Admin))
        {
            return;
        }

        var role = await users.GetOrCreateRoleAsync(RoleNames.Admin, cancellationToken);
        users.AddUserRole(new UserRole { UserId = user.Id, RoleId = role.Id, Role = role });
    }

    public async Task ApplyAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (var email in options.Value.AdminEmails.Where(e => !string.IsNullOrWhiteSpace(e)))
        {
            var user = await users.FindByNormalizedEmailAsync(User.NormalizeEmail(email), cancellationToken);
            if (user is not null)
            {
                await ApplyAsync(user, cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
