using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Identity;

/// <summary>Borrado y anonimización de los datos asociados a un usuario (implementación transaccional en Infrastructure).</summary>
public interface IUserDataEraser
{
    /// <summary>Elimina los datos personales de un usuario.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="utcNow">Hora actual en UTC.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Tarea que termina cuando la operación se completa.</returns>
    Task EraseAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
}

/// <summary>Perfil, seguridad y sesiones del usuario.</summary>
public interface IProfileService
{
    /// <summary>Obtiene el perfil.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>El valor encontrado, o <c>null</c> si no existe.</returns>
    Task<ProfileDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Cambia el nombre.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="displayName">Nombre para mostrar.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UpdateDisplayNameAsync(Guid userId, string displayName, CancellationToken cancellationToken = default);

    /// <summary>Cambia la contraseña y cierra las otras sesiones.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="currentSessionId">Identificador de la sesión actual.</param>
    /// <param name="input">Datos recibidos.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> ChangePasswordAsync(Guid userId, Guid currentSessionId, ChangePasswordInput input, CancellationToken cancellationToken = default);

    /// <summary>Lista las sesiones abiertas.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="currentSessionId">Identificador de la sesión actual.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Los elementos encontrados.</returns>
    Task<IReadOnlyList<ActiveSessionDto>> ListSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken = default);

    /// <summary>Cierra una sesión.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="sessionId">Identificador de la sesión.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Cierra las demás sesiones.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="currentSessionId">Identificador de la sesión actual.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La cantidad resultante.</returns>
    Task<int> RevokeOtherSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken = default);

    /// <summary>Elimina la cuenta y sus datos personales.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="password">Contraseña.</param>
    /// <param name="confirmation">Frase de confirmación.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> DeleteAccountAsync(Guid userId, string? password, string? confirmation, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IProfileService"/>.</summary>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="sessions">Dependencia <see cref="ISessionRepository"/>.</param>
/// <param name="passwords">Dependencia <see cref="IPasswordService"/>.</param>
/// <param name="emailQueue">Dependencia <see cref="IEmailQueue"/>.</param>
/// <param name="sessionCache">Dependencia <see cref="ISessionCache"/>.</param>
/// <param name="eraser">Dependencia <see cref="IUserDataEraser"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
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
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly ISessionRepository _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
    private readonly IPasswordService _passwords = passwords ?? throw new ArgumentNullException(nameof(passwords));
    private readonly IEmailQueue _emailQueue = emailQueue ?? throw new ArgumentNullException(nameof(emailQueue));
    private readonly ISessionCache _sessionCache = sessionCache ?? throw new ArgumentNullException(nameof(sessionCache));
    private readonly IUserDataEraser _eraser = eraser ?? throw new ArgumentNullException(nameof(eraser));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <summary>Frase para confirmar la eliminación.</summary>
    public const string DeleteConfirmationPhrase = "ELIMINAR";

    /// <inheritdoc />
    public async Task<ProfileDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindWithDetailsAsync(userId, cancellationToken).ConfigureAwait(false);
        return user is null
            ? null
            : new ProfileDto(user.Id, user.Email, user.DisplayName, user.IsEmailVerified, user.Password is not null,
                user.ExternalLogins.Select(l => l.Provider).OrderBy(p => p).ToList(), user.CreatedAt);
    }

    /// <inheritdoc />
    public async Task<Result> UpdateDisplayNameAsync(Guid userId, string displayName, CancellationToken cancellationToken = default)
    {
        var name = displayName?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 80)
        {
            return Result.Invalid(ErrorMessages.ElNombreDebeTenerEntre2Y80, "DisplayName");
        }

        var user = await _users.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Result.NotFound();
        }

        user.DisplayName = name;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(userId);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ChangePasswordAsync(Guid userId, Guid currentSessionId, ChangePasswordInput input, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindWithDetailsAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Result.NotFound();
        }

        var errors = new ValidationErrors();
        if (user.Password is not null &&
            _passwords.Verify(user, user.Password.PasswordHash, input.CurrentPassword ?? string.Empty) == PasswordCheck.Failed)
        {
            errors.Add(nameof(ChangePasswordInput.CurrentPassword), ErrorMessages.LaContrasenaActualNoEsCorrecta);
        }

        foreach (var message in PasswordPolicy.Validate(input.NewPassword, user.Email))
        {
            errors.Add(nameof(ChangePasswordInput.NewPassword), message);
        }

        errors.AddIf(input.NewPassword != input.ConfirmPassword, nameof(ChangePasswordInput.ConfirmPassword), ErrorMessages.LasContrasenasNoCoinciden);
        if (errors.HasErrors)
        {
            return errors.ToResult();
        }

        var now = _clock.UtcNow;
        AccountRecoveryService.SetPassword(_users, _passwords, user, input.NewPassword, now);
        foreach (var session in await _sessions.ListActiveAsync(userId, now, cancellationToken).ConfigureAwait(false))
        {
            if (session.Id != currentSessionId)
            {
                session.Revoke(now, "PasswordChanged");
            }
        }

        _emailQueue.Enqueue(user.Email, EmailTemplates.PasswordChanged(user.DisplayName));
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(userId);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ActiveSessionDto>> ListSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken = default) =>
        (await _sessions.ListActiveAsync(userId, _clock.UtcNow, cancellationToken).ConfigureAwait(false))
        .OrderByDescending(s => s.Id == currentSessionId).ThenByDescending(s => s.LastSeenAt)
        .Select(s => new ActiveSessionDto(s.Id, s.CreatedAt, s.LastSeenAt, s.IpAddress, s.UserAgent, s.AuthMethod, s.Id == currentSessionId))
        .ToList();

    /// <inheritdoc />
    public async Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await _sessions.FindWithUserAsync(sessionId, cancellationToken).ConfigureAwait(false);
        if (session is null || session.UserId != userId)
        {
            return Result.NotFound(ErrorMessages.SesionNoEncontrada);
        }

        session.Revoke(_clock.UtcNow, "RevokedByUser");
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(userId);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<int> RevokeOtherSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var count = 0;
        foreach (var session in await _sessions.ListActiveAsync(userId, now, cancellationToken).ConfigureAwait(false))
        {
            if (session.Id == currentSessionId)
            {
                continue;
            }

            session.Revoke(now, "RevokedByUser");
            count++;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(userId);
        return count;
    }

    /// <inheritdoc />
    public async Task<Result> DeleteAccountAsync(Guid userId, string? password, string? confirmation, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindWithDetailsAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.NotFound();
        }

        if (user.Password is not null)
        {
            if (_passwords.Verify(user, user.Password.PasswordHash, password ?? string.Empty) == PasswordCheck.Failed)
            {
                return Result.Invalid(ErrorMessages.LaContrasenaNoEsCorrecta, "Password");
            }
        }
        else if (!string.Equals(confirmation?.Trim(), DeleteConfirmationPhrase, StringComparison.Ordinal))
        {
            return Result.Invalid(ErrorMessages.Format(ErrorMessages.EscribeParaConfirmar, DeleteConfirmationPhrase), "Confirmation");
        }

        await _eraser.EraseAsync(userId, _clock.UtcNow, cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(userId);
        return Result.Success();
    }
}
