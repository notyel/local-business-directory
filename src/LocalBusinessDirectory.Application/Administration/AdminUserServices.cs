using System.Text.Json;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Identity;

namespace LocalBusinessDirectory.Application.Administration;

/// <summary>Fila del listado de auditoría.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="OccurredAt">Momento en que ocurrió (UTC).</param>
/// <param name="UserId">Identificador del usuario.</param>
/// <param name="UserEmail">Correo del usuario.</param>
/// <param name="Action">Acción.</param>
/// <param name="EntityType">Tipo de entidad.</param>
/// <param name="EntityId">Identificador de la entidad.</param>
/// <param name="Details">Detalle.</param>
/// <param name="IpAddress">Dirección IP.</param>
public sealed record AuditLogRow(long Id, DateTime OccurredAt, Guid? UserId, string? UserEmail, string Action, string EntityType, string? EntityId, string? Details, string? IpAddress);

/// <summary>Persistencia de la auditoría.</summary>
public interface IAuditLogRepository : IRepository<AuditLog>
{
    /// <summary>Busca en la auditoría.</summary>
    /// <param name="action">Acción.</param>
    /// <param name="entityType">Tipo de entidad.</param>
    /// <param name="entityId">Identificador de la entidad.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<AuditLogRow>> SearchAsync(string? action, string? entityType, string? entityId, int page, int pageSize, CancellationToken cancellationToken = default);
}

/// <summary>Registro y consulta de auditoría.</summary>
public interface IAuditService
{
    /// <summary>Agrega el registro; se confirma con la unidad de trabajo de la operación auditada.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="action">Acción.</param>
    /// <param name="entityType">Tipo de entidad.</param>
    /// <param name="entityId">Identificador de la entidad.</param>
    /// <param name="details">Detalle.</param>
    void Record(Actor? actor, string action, string entityType, object? entityId, object? details = null);

    /// <summary>Busca en la auditoría.</summary>
    /// <param name="action">Acción.</param>
    /// <param name="entityType">Tipo de entidad.</param>
    /// <param name="entityId">Identificador de la entidad.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<AuditLogRow>> SearchAsync(string? action, string? entityType, string? entityId, int page, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IAuditService"/>.</summary>
/// <param name="repository">Dependencia <see cref="IAuditLogRepository"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class AuditService(IAuditLogRepository repository, IClock clock) : IAuditService
{
    private readonly IAuditLogRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public void Record(Actor? actor, string action, string entityType, object? entityId, object? details = null) =>
        _repository.Add(new AuditLog
        {
            UserId = actor?.UserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId?.ToString(),
            Details = details is null ? null : JsonSerializer.Serialize(details),
            IpAddress = actor?.IpAddress,
            OccurredAt = _clock.UtcNow
        });

    /// <inheritdoc />
    public Task<PagedResult<AuditLogRow>> SearchAsync(string? action, string? entityType, string? entityId, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 50, 50, 100);
        return _repository.SearchAsync(action, entityType, entityId, p, size, cancellationToken);
    }
}

/// <summary>Administración de usuarios.</summary>
public interface IAdminUserService
{
    /// <summary>Busca usuarios.</summary>
    /// <param name="query">Consulta.</param>
    /// <param name="status">Estado.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>La página de resultados.</returns>
    Task<PagedResult<AdminUserRow>> SearchAsync(string? query, UserStatus? status, int page, CancellationToken cancellationToken = default);

    /// <summary>Bloquea un usuario.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> BlockAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Desbloquea un usuario.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> UnblockAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Da o quita el rol de administrador.</summary>
    /// <param name="actor">Usuario que ejecuta la operación.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <param name="isAdmin">Si es administrador.</param>
    /// <param name="cancellationToken">Señal de cancelación.</param>
    /// <returns>Resultado de la operación, con los errores si no se pudo completar.</returns>
    Task<Result> SetAdminAsync(Actor actor, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
}

/// <summary>Implementación de <see cref="IAdminUserService"/>.</summary>
/// <param name="users">Dependencia <see cref="IUserRepository"/>.</param>
/// <param name="sessions">Dependencia <see cref="ISessionRepository"/>.</param>
/// <param name="sessionCache">Dependencia <see cref="ISessionCache"/>.</param>
/// <param name="audit">Dependencia <see cref="IAuditService"/>.</param>
/// <param name="unitOfWork">Dependencia <see cref="IUnitOfWork"/>.</param>
/// <param name="clock">Dependencia <see cref="IClock"/>.</param>
public sealed class AdminUserService(
    IUserRepository users,
    ISessionRepository sessions,
    ISessionCache sessionCache,
    IAuditService audit,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdminUserService
{
    private readonly IUserRepository _users = users ?? throw new ArgumentNullException(nameof(users));
    private readonly ISessionRepository _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
    private readonly ISessionCache _sessionCache = sessionCache ?? throw new ArgumentNullException(nameof(sessionCache));
    private readonly IAuditService _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    private readonly IUnitOfWork _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    private readonly IClock _clock = clock ?? throw new ArgumentNullException(nameof(clock));

    /// <inheritdoc />
    public Task<PagedResult<AdminUserRow>> SearchAsync(string? query, UserStatus? status, int page, CancellationToken cancellationToken = default)
    {
        var (p, size) = Paging.Normalize(page, 25);
        return _users.SearchAsync(query?.Trim(), status, p, size, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result> BlockAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default)
    {
        if (actor.UserId == userId)
        {
            return Result.Invalid(ErrorMessages.NoPuedesBloquearTuPropiaCuenta);
        }

        var user = await _users.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status == UserStatus.Deleted)
        {
            return Result.NotFound();
        }

        var roles = await _users.GetRoleNamesAsync(userId, cancellationToken).ConfigureAwait(false);
        if (roles.Contains(RoleNames.Admin) && await _users.CountActiveUsersInRoleAsync(RoleNames.Admin, cancellationToken).ConfigureAwait(false) <= 1)
        {
            return Result.Invalid(ErrorMessages.DebeExistirAlMenosUnAdministradorActivo);
        }

        var now = _clock.UtcNow;
        user.Status = UserStatus.Blocked;
        user.RotateSecurityStamp();
        foreach (var session in await _sessions.ListActiveAsync(userId, now, cancellationToken).ConfigureAwait(false))
        {
            session.Revoke(now, "BlockedByAdmin");
        }

        _audit.Record(actor, "user.block", "User", userId);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(userId);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> UnblockAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status != UserStatus.Blocked)
        {
            return Result.NotFound();
        }

        user.Status = UserStatus.Active;
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        _audit.Record(actor, "user.unblock", "User", userId);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> SetAdminAsync(Actor actor, Guid userId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindWithDetailsAsync(userId, cancellationToken).ConfigureAwait(false);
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
                return Result.Invalid(ErrorMessages.ElUsuarioDebeVerificarSuCorreoAntesDe);
            }

            var role = await _users.GetOrCreateRoleAsync(RoleNames.Admin, cancellationToken).ConfigureAwait(false);
            _users.AddUserRole(new UserRole { UserId = userId, RoleId = role.Id, Role = role });
            _audit.Record(actor, "user.grant-admin", "User", userId);
        }
        else
        {
            if (current is null)
            {
                return Result.Success();
            }

            if (actor.UserId == userId)
            {
                return Result.Invalid(ErrorMessages.NoPuedesQuitarteElRolDeAdministrador);
            }

            if (await _users.CountActiveUsersInRoleAsync(RoleNames.Admin, cancellationToken).ConfigureAwait(false) <= 1)
            {
                return Result.Invalid(ErrorMessages.DebeExistirAlMenosUnAdministradorActivo);
            }

            _users.RemoveUserRole(current);
            _audit.Record(actor, "user.revoke-admin", "User", userId);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _sessionCache.InvalidateUser(userId);
        return Result.Success();
    }
}
