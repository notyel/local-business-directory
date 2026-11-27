using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Identity;

public interface IExternalAuthService
{
    Task<Result<ExternalSignInResult>> SignInAsync(ExternalIdentity identity, bool persistent, RequestContext context, CancellationToken cancellationToken = default);
    Task<Result> LinkAsync(Guid userId, ExternalIdentity identity, CancellationToken cancellationToken = default);
    Task<Result> UnlinkAsync(Guid userId, string provider, CancellationToken cancellationToken = default);
}

public sealed class ExternalAuthService(
    IUserRepository users,
    IExternalLoginRepository externalLogins,
    IAuthService authService,
    IAdminBootstrapService adminBootstrap,
    IUnitOfWork unitOfWork,
    IClock clock) : IExternalAuthService
{
    public async Task<Result<ExternalSignInResult>> SignInAsync(ExternalIdentity identity, bool persistent, RequestContext context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identity.Provider) || string.IsNullOrWhiteSpace(identity.ProviderKey))
        {
            return Result<ExternalSignInResult>.Invalid("No se pudo obtener la identidad del proveedor.");
        }

        var now = clock.UtcNow;
        var existing = await externalLogins.FindAsync(identity.Provider, identity.ProviderKey, cancellationToken);
        if (existing is not null)
        {
            var linkedUser = existing.User;
            if (linkedUser.Status != UserStatus.Active)
            {
                return Result.Success(new ExternalSignInResult(ExternalSignInStatus.Blocked, null, linkedUser.Email, false));
            }

            existing.LastUsedAt = now;
            linkedUser.RegisterSuccessfulLogin(now);
            var session = await authService.CreateSessionAsync(linkedUser, persistent, identity.Provider, context, cancellationToken);
            return Result.Success(new ExternalSignInResult(ExternalSignInStatus.SignedIn, session, linkedUser.Email, false));
        }

        if (!EmailQueue.IsValidAddress(identity.Email))
        {
            return Result<ExternalSignInResult>.Invalid("El proveedor no compartió un correo electrónico válido. Autoriza el acceso al correo e inténtalo de nuevo.");
        }

        var email = identity.Email!.Trim();
        var normalized = User.NormalizeEmail(email);
        var user = await users.FindByNormalizedEmailAsync(normalized, cancellationToken);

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
            var linkedSession = await authService.CreateSessionAsync(user, persistent, identity.Provider, context, cancellationToken);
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
        users.Add(newUser);
        AddLogin(newUser.Id, identity, now);
        await adminBootstrap.ApplyAsync(newUser, cancellationToken);
        var newSession = await authService.CreateSessionAsync(newUser, persistent, identity.Provider, context, cancellationToken);
        return Result.Success(new ExternalSignInResult(ExternalSignInStatus.SignedIn, newSession, email, true));
    }

    public async Task<Result> LinkAsync(Guid userId, ExternalIdentity identity, CancellationToken cancellationToken = default)
    {
        var existing = await externalLogins.FindAsync(identity.Provider, identity.ProviderKey, cancellationToken);
        if (existing is not null)
        {
            return existing.UserId == userId
                ? Result.Success()
                : Result.Invalid("Esta cuenta del proveedor ya está vinculada a otro usuario.");
        }

        var logins = await externalLogins.ListByUserAsync(userId, cancellationToken);
        if (logins.Any(l => l.Provider == identity.Provider))
        {
            return Result.Invalid("Ya tienes una cuenta de este proveedor vinculada.");
        }

        AddLogin(userId, identity, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UnlinkAsync(Guid userId, string provider, CancellationToken cancellationToken = default)
    {
        var user = await users.FindWithDetailsAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result.NotFound();
        }

        var login = user.ExternalLogins.FirstOrDefault(l => l.Provider == provider);
        if (login is null)
        {
            return Result.NotFound("El proveedor no está vinculado.");
        }

        if (user.Password is null && user.ExternalLogins.Count <= 1)
        {
            return Result.Invalid("No puedes desvincular tu único método de acceso. Crea primero una contraseña.");
        }

        externalLogins.Remove(login);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private void AddLogin(Guid userId, ExternalIdentity identity, DateTime now) =>
        externalLogins.Add(new ExternalLogin
        {
            UserId = userId,
            Provider = identity.Provider,
            ProviderKey = identity.ProviderKey,
            ProviderEmail = identity.Email,
            CreatedAt = now,
            LastUsedAt = now
        });
}
