using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Identity;

/// <summary>Inicio de sesión y vinculación de cuentas externas.</summary>
public interface IExternalAuthService
{
    /// <summary>Inicia sesión con una cuenta externa.</summary>
    /// <param name="identity">Identidad externa.</param>
    /// <param name="persistent">Si la sesión es persistente.</param>
    /// <param name="context">Contexto de la petición.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación; si tiene éxito, incluye el valor (<c>ExternalSignInResult</c>).</returns>
    Task<Result<ExternalSignInResult>> SignInAsync(ExternalIdentity identity, bool persistent, RequestContext context, CancellationToken cancellationToken = default);

    /// <summary>Vincula una cuenta externa.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="identity">Identidad externa.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> LinkAsync(Guid userId, ExternalIdentity identity, CancellationToken cancellationToken = default);

    /// <summary>Desvincula una cuenta externa.</summary>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="provider">Proveedor externo.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UnlinkAsync(Guid userId, string provider, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IExternalAuthService"/>.</summary>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="externalLogins">Dependencia <see cref="IExternalLoginRepository"/>.</param>
/// <param name="authService">Dependencia <see cref="IAuthService"/>.</param>
/// <param name="adminBootstrap">Dependencia <see cref="IAdminBootstrapService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class ExternalAuthService(
    IUserRepository users,
    IExternalLoginRepository externalLogins,
    IAuthService authService,
    IAdminBootstrapService adminBootstrap,
    IUnitOfWork unitOfWork,
    IClock clock) : IExternalAuthService
{
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly IExternalLoginRepository _externalLogins = externalLogins ?? throw new ArgumentNullException(nameof(externalLogins));
    private readonly IAuthService _authService = authService ?? throw new ArgumentNullException(nameof(authService));
    private readonly IAdminBootstrapService _adminBootstrap = adminBootstrap ?? throw new ArgumentNullException(nameof(adminBootstrap));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public async Task<Result<ExternalSignInResult>> SignInAsync(ExternalIdentity identity, bool persistent, RequestContext context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identity.Provider) || string.IsNullOrWhiteSpace(identity.ProviderKey))
        {
            return Result<ExternalSignInResult>.Invalid(ErrorMessages.NoSePudoObtenerLaIdentidadDelProveedor);
        }

        var now = _clock.UtcNow;
        var existing = await _externalLogins.FindAsync(identity.Provider, identity.ProviderKey, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            var linkedUser = existing.User;
            if (linkedUser.Status != UserStatus.Active)
            {
                return Result.Success(new ExternalSignInResult(ExternalSignInStatus.Blocked, null, linkedUser.Email, false));
            }

            existing.LastUsedAt = now;
            linkedUser.RegisterSuccessfulLogin(now);
            var session = await _authService.CreateSessionAsync(linkedUser, persistent, identity.Provider, context, cancellationToken).ConfigureAwait(false);
            return Result.Success(new ExternalSignInResult(ExternalSignInStatus.SignedIn, session, linkedUser.Email, false));
        }

        if (!EmailQueue.IsValidAddress(identity.Email))
        {
            return Result<ExternalSignInResult>.Invalid(ErrorMessages.ElProveedorNoCompartioUnCorreoElectronicoValido);
        }

        var email = identity.Email!.Trim();
        var normalized = User.NormalizeEmail(email);
        var user = await _users.FindByNormalizedEmailAsync(normalized, cancellationToken).ConfigureAwait(false);

        if (user is not null)
        {
            // Vinculación automática solo si ambas partes garantizan la propiedad del correo.
            if (!identity.EmailVerified || !user.IsEmailVerified || user.Status == UserStatus.Deleted)
            {
                return Result.Success(new ExternalSignInResult(ExternalSignInStatus.RequiresLocalLogin, null, email, false));
            }

            if (user.Status != UserStatus.Active)
            {
                return Result.Success(new ExternalSignInResult(ExternalSignInStatus.Blocked, null, email, false));
            }

            AddLogin(user.Id, identity, now);
            user.RegisterSuccessfulLogin(now);
            var linkedSession = await _authService.CreateSessionAsync(user, persistent, identity.Provider, context, cancellationToken).ConfigureAwait(false);
            return Result.Success(new ExternalSignInResult(ExternalSignInStatus.SignedIn, linkedSession, email, false));
        }

        var displayName = string.IsNullOrWhiteSpace(identity.DisplayName) ? email.Split('@')[0] : identity.DisplayName.Trim();
        var newUser = new User
        {
            Email = email,
            NormalizedEmail = normalized,
            DisplayName = displayName.Length > 80 ? displayName[..80] : displayName,
            EmailVerifiedAt = identity.EmailVerified ? now : null,
            LastLoginAt = now
        };
        _users.Add(newUser);
        AddLogin(newUser.Id, identity, now);
        await _adminBootstrap.ApplyAsync(newUser, cancellationToken).ConfigureAwait(false);
        var newSession = await _authService.CreateSessionAsync(newUser, persistent, identity.Provider, context, cancellationToken).ConfigureAwait(false);
        return Result.Success(new ExternalSignInResult(ExternalSignInStatus.SignedIn, newSession, email, true));
    }

    /// <inheritdoc />
    public async Task<Result> LinkAsync(Guid userId, ExternalIdentity identity, CancellationToken cancellationToken = default)
    {
        var existing = await _externalLogins.FindAsync(identity.Provider, identity.ProviderKey, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            return existing.UserId == userId
                ? Result.Success()
                : Result.Invalid(ErrorMessages.EstaCuentaDelProveedorYaEstaVinculadaA);
        }

        var logins = await _externalLogins.ListByUserAsync(userId, cancellationToken).ConfigureAwait(false);
        if (logins.Any(l => l.Provider == identity.Provider))
        {
            return Result.Invalid(ErrorMessages.YaTienesUnaCuentaDeEsteProveedorVinculada);
        }

        AddLogin(userId, identity, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> UnlinkAsync(Guid userId, string provider, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindWithDetailsAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Result.NotFound();
        }

        var login = user.ExternalLogins.FirstOrDefault(l => l.Provider == provider);
        if (login is null)
        {
            return Result.NotFound(ErrorMessages.ElProveedorNoEstaVinculado);
        }

        if (user.Password is null && user.ExternalLogins.Count <= 1)
        {
            return Result.Invalid(ErrorMessages.NoPuedesDesvincularTuUnicoMetodoDeAcceso);
        }

        _externalLogins.Remove(login);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private void AddLogin(Guid userId, ExternalIdentity identity, DateTime now) =>
        _externalLogins.Add(new ExternalLogin
        {
            UserId = userId,
            Provider = identity.Provider,
            ProviderKey = identity.ProviderKey,
            ProviderEmail = identity.Email,
            CreatedAt = now,
            LastUsedAt = now
        });
}
