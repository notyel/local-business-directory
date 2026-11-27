using System.Text.Json;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Administration;

public sealed record AuditLogRow(long Id, DateTime OccurredAt, Guid? UserId, string? UserEmail, string Action, string EntityType, string? EntityId, string? Details, string? IpAddress);

public interface IAuditLogRepository : IRepository<AuditLog>
{
    Task<PagedResult<AuditLogRow>> SearchAsync(string? action, string? entityType, string? entityId, int page, int pageSize, CancellationToken cancellationToken = default);
}

public interface IAuditService
{
    /// <summary>Agrega el registro; se confirma con la unidad de trabajo de la operación auditada.</summary>
    void Record(Actor? actor, string action, string entityType, object? entityId, object? details = null);
    Task<PagedResult<AuditLogRow>> SearchAsync(string? action, string? entityType, string? entityId, int page, CancellationToken cancellationToken = default);
}

public sealed class AuditService(IAuditLogRepository repository, IClock clock) : IAuditService
{
    public void Record(Actor? actor, string action, string entityType, object? entityId, object? details = null) =>
        repository.Add(new AuditLog
        {
            UserId = actor?.UserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId?.ToString(),
            Details = details is null ? null : JsonSerializer.Serialize(details),
            IpAddress = actor?.IpAddress,
            OccurredAt = clock.UtcNow
        });

    public Task<PagedResult<AuditLogRow>> SearchAsync(string? action, string? entityType, string? entityId, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 50, 50, 100);
        return repository.SearchAsync(action, entityType, entityId, p, size, cancellationToken);
    }
}

public interface IAdminUserService
{
    Task<PagedResult<AdminUserRow>> SearchAsync(string? query, UserStatus? status, int page, CancellationToken cancellationToken = default);
    Task<Result> BlockAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default);
    Task<Result> UnblockAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default);
    Task<Result> SetAdminAsync(Actor actor, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
}

public sealed class AdminUserService(
    IUserRepository users,
    ISessionRepository sessions,
    ISessionCache sessionCache,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdminUserService
{
    public Task<PagedResult<AdminUserRow>> SearchAsync(string? query, UserStatus? status, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return users.SearchAsync(query?.Trim(), status, p, size, cancellationToken);
    }

    public async Task<Result> BlockAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default)
    {
        if (actor.UserId == userId)
        {
            return Result.Invalid("No puedes bloquear tu propia cuenta.");
        }

        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.NotFound();
        }

        var roles = await users.GetRoleNamesAsync(userId, cancellationToken);
        if (roles.Contains(RoleNames.Admin) && await users.CountActiveUsersInRoleAsync(RoleNames.Admin, cancellationToken) <= 1)
        {
            return Result.Invalid("Debe existir al menos un administrador activo.");
        }

        var now = clock.UtcNow;
        user.Status = UserStatus.Blocked;
        user.RotateSecurityStamp();
        foreach (var session in await sessions.ListActiveAsync(userId, now, cancellationToken))
        {
            session.Revoke(now, "BlockedByAdmin");
        }

        audit.Record(actor, "user.block", "User", userId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(userId);
        return Result.Success();
    }

    public async Task<Result> UnblockAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null || user.Status != UserStatus.Blocked)
        {
            return Result.NotFound();
        }

        user.Status = UserStatus.Active;
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        audit.Record(actor, "user.unblock", "User", userId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> SetAdminAsync(Actor actor, Guid userId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var user = await users.FindWithDetailsAsync(userId, cancellationToken);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.NotFound();
        }

        var current = user.Roles.FirstOrDefault(r => r.Role.Name == RoleNames.Admin);
        if (isAdmin)
        {
            if (current is not null)
            {
                return Result.Success();
            }

            if (!user.IsEmailVerified)
            {
                return Result.Invalid("El usuario debe verificar su correo antes de ser administrador.");
            }

            var role = await users.GetOrCreateRoleAsync(RoleNames.Admin, cancellationToken);
            users.AddUserRole(new UserRole { UserId = userId, RoleId = role.Id, Role = role });
            audit.Record(actor, "user.grant-admin", "User", userId);
        }
        else
        {
            if (current is null)
            {
                return Result.Success();
            }

            if (actor.UserId == userId)
            {
                return Result.Invalid("No puedes quitarte el rol de administrador.");
            }

            if (await users.CountActiveUsersInRoleAsync(RoleNames.Admin, cancellationToken) <= 1)
            {
                return Result.Invalid("Debe existir al menos un administrador activo.");
            }

            users.RemoveUserRole(current);
            audit.Record(actor, "user.revoke-admin", "User", userId);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessionCache.InvalidateUser(userId);
        return Result.Success();
    }
}
