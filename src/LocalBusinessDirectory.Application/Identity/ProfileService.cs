using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Identity;

/// <summary>Borrado y anonimización de los datos asociados a un usuario (implementación transaccional en Infrastructure).</summary>
public interface IUserDataEraser
{
    Task EraseAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
}

public interface IProfileService
{
    Task<ProfileDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result> UpdateDisplayNameAsync(Guid userId, string displayName, CancellationToken cancellationToken = default);
    Task<Result> ChangePasswordAsync(Guid userId, Guid currentSessionId, ChangePasswordInput input, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ActiveSessionDto>> ListSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken = default);
    Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);
    Task<int> RevokeOtherSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken = default);
    Task<Result> DeleteAccountAsync(Guid userId, string? password, string? confirmation, CancellationToken cancellationToken = default);
}

public sealed class ProfileService(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordService passwords,
    IEmailQueue emailQueue,
    ISessionCache sessionCache,
    IUserDataEraser eraser,
    IUnitOfWork unitOfWork,
    IClock clock) : IProfileService
{
    public const string DeleteConfirmationPhrase = "ELIMINAR";

    public async Task<ProfileDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await users.FindWithDetailsAsync(userId, cancellationToken);
        return user is null
            ? null
            : new ProfileDto(user.Id, user.Email, user.DisplayName, user.IsEmailVerified, user.Password is not null,
                user.ExternalLogins.Select(l => l.Provider).OrderBy(p => p).ToList(), user.CreatedAt);
    }

    public async Task<Result> UpdateDisplayNameAsync(Guid userId, string displayName, CancellationToken cancellationToken = default)
    {
        var name = displayName?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 80)
        {
            return Result.Invalid("El nombre debe tener entre 2 y 80 caracteres.", "DisplayName");
        }

        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result.NotFound();
        }

        user.DisplayName = name;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(userId);
        return Result.Success();
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, Guid currentSessionId, ChangePasswordInput input, CancellationToken cancellationToken = default)
    {
        var user = await users.FindWithDetailsAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result.NotFound();
        }

        var errors = new ValidationErrors();
        if (user.Password is not null &&
            passwords.Verify(user, user.Password.PasswordHash, input.CurrentPassword ?? string.Empty) == PasswordCheck.Failed)
        {
            errors.Add(nameof(ChangePasswordInput.CurrentPassword), "La contraseña actual no es correcta.");
        }

        foreach (var message in PasswordPolicy.Validate(input.NewPassword, user.Email))
        {
            errors.Add(nameof(ChangePasswordInput.NewPassword), message);
        }

        errors.AddIf(input.NewPassword != input.ConfirmPassword, nameof(ChangePasswordInput.ConfirmPassword), "Las contraseñas no coinciden.");
        if (errors.HasErrors)
        {
            return errors.ToResult();
        }

        var now = clock.UtcNow;
        AccountRecoveryService.SetPassword(users, passwords, user, input.NewPassword, now);
        foreach (var session in await sessions.ListActiveAsync(userId, now, cancellationToken))
        {
            if (session.Id != currentSessionId)
            {
                session.Revoke(now, "PasswordChanged");
            }
        }

        emailQueue.Enqueue(user.Email, EmailTemplates.PasswordChanged(user.DisplayName));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(userId);
        return Result.Success();
    }

    public async Task<IReadOnlyList<ActiveSessionDto>> ListSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken = default) =>
        (await sessions.ListActiveAsync(userId, clock.UtcNow, cancellationToken))
        .OrderByDescending(s => s.Id == currentSessionId).ThenByDescending(s => s.LastSeenAt)
        .Select(s => new ActiveSessionDto(s.Id, s.CreatedAt, s.LastSeenAt, s.IpAddress, s.UserAgent, s.AuthMethod, s.Id == currentSessionId))
        .ToList();

    public async Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await sessions.FindWithUserAsync(sessionId, cancellationToken);
        if (session is null || session.UserId != userId)
        {
            return Result.NotFound("Sesión no encontrada.");
        }

        session.Revoke(clock.UtcNow, "RevokedByUser");
        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(userId);
        return Result.Success();
    }

    public async Task<int> RevokeOtherSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var count = 0;
        foreach (var session in await sessions.ListActiveAsync(userId, now, cancellationToken))
        {
            if (session.Id == currentSessionId)
            {
                continue;
            }

            session.Revoke(now, "RevokedByUser");
            count++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(userId);
        return count;
    }

    public async Task<Result> DeleteAccountAsync(Guid userId, string? password, string? confirmation, CancellationToken cancellationToken = default)
    {
        var user = await users.FindWithDetailsAsync(userId, cancellationToken);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.NotFound();
        }

        if (user.Password is not null)
        {
            if (passwords.Verify(user, user.Password.PasswordHash, password ?? string.Empty) == PasswordCheck.Failed)
            {
                return Result.Invalid("La contraseña no es correcta.", "Password");
            }
        }
        else if (!string.Equals(confirmation?.Trim(), DeleteConfirmationPhrase, StringComparison.Ordinal))
        {
            return Result.Invalid($"Escribe {DeleteConfirmationPhrase} para confirmar.", "Confirmation");
        }

        await eraser.EraseAsync(userId, clock.UtcNow, cancellationToken);
        sessionCache.InvalidateUser(userId);
        return Result.Success();
    }
}
