using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Application.Administration;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LocalBusinessDirectory.Infrastructure.Repositories;

public abstract class EfRepository<T>(AppDbContext db) : IRepository<T> where T : class
{
    protected AppDbContext Db { get; } = db;

    public void Add(T entity) => Db.Set<T>().Add(entity);

    public void Remove(T entity) => Db.Set<T>().Remove(entity);
}

internal static class QueryableExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, page, pageSize, total);
    }

    /// <summary>Escapa comodines de LIKE.</summary>
    public static string LikePattern(string term) =>
        "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}

public sealed class UserRepository(AppDbContext db) : EfRepository<User>(db), IUserRepository
{
    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        Db.Users.Include(u => u.Password).FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<User?> FindWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Users.Include(u => u.Password).Include(u => u.ExternalLogins).Include(u => u.Roles).ThenInclude(r => r.Role)
            .AsSplitQuery().FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        Db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

    public async Task<IReadOnlyList<string>> GetRoleNamesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await Db.UserRoles.Where(r => r.UserId == userId).Select(r => r.Role.Name).OrderBy(n => n).ToListAsync(cancellationToken);

    public async Task<Role> GetOrCreateRoleAsync(string name, CancellationToken cancellationToken = default)
    {
        var role = await Db.Roles.FirstOrDefaultAsync(r => r.Name == name, cancellationToken);
        if (role is null)
        {
            role = new Role { Name = name };
            Db.Roles.Add(role);
        }

        return role;
    }

    public Task<int> CountActiveUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default) =>
        Db.UserRoles.CountAsync(r => r.Role.Name == roleName && r.User.Status == UserStatus.Active, cancellationToken);

    public Task<PagedResult<AdminUserRow>> SearchAsync(string? query, UserStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var users = Db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = QueryableExtensions.LikePattern(query);
            users = users.Where(u => EF.Functions.ILike(u.Email, pattern) || EF.Functions.ILike(u.DisplayName, pattern));
        }

        if (status is not null)
        {
            users = users.Where(u => u.Status == status);
        }

        return users.OrderByDescending(u => u.CreatedAt)
            .Select(u => new AdminUserRow(
                u.Id, u.Email, u.DisplayName, u.Status, u.EmailVerifiedAt != null,
                u.Roles.Any(r => r.Role.Name == RoleNames.Admin), u.CreatedAt, u.LastLoginAt,
                Db.Businesses.Count(b => b.OwnerId == u.Id)))
            .ToPagedAsync(page, pageSize, cancellationToken);
    }

    public void AddCredential(PasswordCredential credential) => Db.PasswordCredentials.Add(credential);

    public void RemoveCredential(PasswordCredential credential) => Db.PasswordCredentials.Remove(credential);

    public void AddUserRole(UserRole userRole) => Db.UserRoles.Add(userRole);

    public void RemoveUserRole(UserRole userRole) => Db.UserRoles.Remove(userRole);
}

public sealed class SessionRepository(AppDbContext db) : EfRepository<UserSession>(db), ISessionRepository
{
    public Task<UserSession?> FindWithUserAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        Db.UserSessions.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

    public async Task<IReadOnlyList<UserSession>> ListActiveAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        await Db.UserSessions.Where(s => s.UserId == userId && s.RevokedAt == null && s.ExpiresAt > utcNow).ToListAsync(cancellationToken);

    public Task<int> DeleteExpiredAsync(DateTime olderThanUtc, CancellationToken cancellationToken = default) =>
        Db.UserSessions.Where(s => s.ExpiresAt < olderThanUtc || (s.RevokedAt != null && s.RevokedAt < olderThanUtc)).ExecuteDeleteAsync(cancellationToken);
}

public sealed class TokenRepository(AppDbContext db) : EfRepository<UserToken>(db), ITokenRepository
{
    public Task<UserToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        Db.UserTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<UserToken>> ListPendingAsync(Guid userId, TokenPurpose purpose, DateTime utcNow, CancellationToken cancellationToken = default) =>
        await Db.UserTokens.Where(t => t.UserId == userId && t.Purpose == purpose && t.ConsumedAt == null && t.ExpiresAt > utcNow).ToListAsync(cancellationToken);

    public Task<int> DeleteStaleAsync(DateTime olderThanUtc, CancellationToken cancellationToken = default) =>
        Db.UserTokens.Where(t => t.ExpiresAt < olderThanUtc || (t.ConsumedAt != null && t.ConsumedAt < olderThanUtc)).ExecuteDeleteAsync(cancellationToken);
}

public sealed class ExternalLoginRepository(AppDbContext db) : EfRepository<ExternalLogin>(db), IExternalLoginRepository
{
    public Task<ExternalLogin?> FindAsync(string provider, string providerKey, CancellationToken cancellationToken = default) =>
        Db.ExternalLogins.Include(l => l.User).FirstOrDefaultAsync(l => l.Provider == provider && l.ProviderKey == providerKey, cancellationToken);

    public async Task<IReadOnlyList<ExternalLogin>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await Db.ExternalLogins.Where(l => l.UserId == userId).ToListAsync(cancellationToken);
}

public sealed class LoginAttemptRepository(AppDbContext db) : EfRepository<LoginAttempt>(db), ILoginAttemptRepository;

public sealed class AuditLogRepository(AppDbContext db) : EfRepository<AuditLog>(db), IAuditLogRepository
{
    public Task<PagedResult<AuditLogRow>> SearchAsync(string? action, string? entityType, string? entityId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var logs = Db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(action))
        {
            logs = logs.Where(l => l.Action.StartsWith(action));
        }

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            logs = logs.Where(l => l.EntityType == entityType);
        }

        if (!string.IsNullOrWhiteSpace(entityId))
        {
            logs = logs.Where(l => l.EntityId == entityId);
        }

        return logs.OrderByDescending(l => l.Id)
            .Select(l => new AuditLogRow(l.Id, l.OccurredAt, l.UserId, Db.Users.Where(u => u.Id == l.UserId).Select(u => u.Email).FirstOrDefault(),
                l.Action, l.EntityType, l.EntityId, l.Details, l.IpAddress))
            .ToPagedAsync(page, pageSize, cancellationToken);
    }
}

/// <summary>Elimina y anonimiza los datos de un usuario en una sola transacción (Ley 1581 de 2012).</summary>
public sealed class UserDataEraser(AppDbContext db, IFileStorage storage) : IUserDataEraser
{
    public async Task EraseAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var reviewedBusinessIds = await db.Reviews.Where(r => r.UserId == userId).Select(r => r.BusinessId).Distinct().ToListAsync(cancellationToken);
        var favoriteBusinessIds = await db.Favorites.Where(f => f.UserId == userId).Select(f => f.BusinessId).Distinct().ToListAsync(cancellationToken);
        var photoKeys = await db.ReviewPhotos.Where(p => p.Review.UserId == userId).Select(p => p.StorageKey).ToListAsync(cancellationToken);

        await db.Reviews.Where(r => r.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.Favorites.Where(f => f.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.ExternalLogins.Where(l => l.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.PasswordCredentials.Where(p => p.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.UserTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.UserRoles.Where(r => r.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await db.UserSessions.Where(s => s.UserId == userId && s.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, utcNow).SetProperty(x => x.RevokedReason, "AccountDeleted"), cancellationToken);
        await db.OwnershipClaims.Where(c => c.ClaimantId == userId && c.Status == Domain.Engagement.ClaimStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, Domain.Engagement.ClaimStatus.Rejected)
                .SetProperty(x => x.ReviewNote, "Cuenta eliminada por el usuario.").SetProperty(x => x.ReviewedAt, utcNow), cancellationToken);
        await db.Businesses.IgnoreQueryFilters().Where(b => b.OwnerId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.OwnerId, (Guid?)null)
                .SetProperty(x => x.Status, Domain.Businesses.BusinessStatus.Unpublished)
                .SetProperty(x => x.StatusReason, "Sin propietario: puede reclamarse.")
                .SetProperty(x => x.UpdatedAt, utcNow), cancellationToken);
        await db.Users.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, UserStatus.Deleted)
                .SetProperty(x => x.Email, "eliminado+" + userId.ToString("N") + "@invalid.local")
                .SetProperty(x => x.NormalizedEmail, "ELIMINADO+" + userId.ToString("N").ToUpper() + "@INVALID.LOCAL")
                .SetProperty(x => x.DisplayName, "Usuario eliminado")
                .SetProperty(x => x.EmailVerifiedAt, (DateTime?)null)
                .SetProperty(x => x.SecurityStamp, User.NewSecurityStamp())
                .SetProperty(x => x.UpdatedAt, utcNow), cancellationToken);

        foreach (var businessId in reviewedBusinessIds)
        {
            await BusinessStats.RecalculateRatingAsync(db, businessId, cancellationToken);
        }

        foreach (var businessId in favoriteBusinessIds)
        {
            await BusinessStats.RecalculateFavoritesAsync(db, businessId, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        // Las fotos de las reseñas borradas (en cascada) se eliminan del almacenamiento después de confirmar.
        foreach (var key in photoKeys)
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
    }
}

internal static class BusinessStats
{
    // Ambos recálculos bloquean primero la fila del negocio (FOR UPDATE) y cuentan en una sentencia posterior del
    // mismo lote (Npgsql lo envía como una sola transacción implícita). En READ COMMITTED cada sentencia toma una foto
    // nueva al empezar, así que el conteo se hace después de obtener el bloqueo y ve todas las reseñas o favoritos
    // confirmados por quien lo tenía antes: dos recálculos simultáneos nunca dejan un valor desactualizado.

    public static async Task RecalculateRatingAsync(AppDbContext db, Guid businessId, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT 1 FROM businesses WHERE id = {businessId} FOR UPDATE;
            UPDATE businesses b SET
              review_count = s.cnt,
              rating_average = s.avg
            FROM (SELECT count(*)::int AS cnt, coalesce(round(avg(rating)::numeric, 2), 0) AS avg
                  FROM reviews WHERE business_id = {businessId} AND status = 1) s
            WHERE b.id = {businessId};
            """, cancellationToken);
        await SyncTrackedAsync(db, businessId, cancellationToken);
    }

    public static async Task<int> RecalculateFavoritesAsync(AppDbContext db, Guid businessId, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT 1 FROM businesses WHERE id = {businessId} FOR UPDATE;
            UPDATE businesses SET favorite_count = (SELECT count(*)::int FROM favorites WHERE business_id = {businessId})
            WHERE id = {businessId};
            """, cancellationToken);
        return (await SyncTrackedAsync(db, businessId, cancellationToken))?.FavoriteCount ?? 0;
    }

    private sealed record Stats(uint RowVersion, decimal RatingAverage, int ReviewCount, int FavoriteCount);

    /// <summary>Lleva los valores recalculados y la nueva versión de la fila a la entidad rastreada, si la hay.</summary>
    private static async Task<Stats?> SyncTrackedAsync(AppDbContext db, Guid businessId, CancellationToken cancellationToken)
    {
        var stats = await db.Businesses.IgnoreQueryFilters().AsNoTracking().Where(b => b.Id == businessId)
            .Select(b => new Stats(b.RowVersion, b.RatingAverage, b.ReviewCount, b.FavoriteCount))
            .FirstOrDefaultAsync(cancellationToken);
        var entry = db.ChangeTracker.Entries<Business>().FirstOrDefault(e => e.Entity.Id == businessId);
        if (stats is null || entry is null)
        {
            return stats;
        }

        entry.Property(b => b.RowVersion).OriginalValue = stats.RowVersion;
        entry.Entity.RowVersion = stats.RowVersion;
        foreach (var (name, value) in new (string, object)[] { (nameof(Business.RatingAverage), stats.RatingAverage), (nameof(Business.ReviewCount), stats.ReviewCount), (nameof(Business.FavoriteCount), stats.FavoriteCount) })
        {
            var property = entry.Property(name);
            property.CurrentValue = value;
            property.OriginalValue = value;
        }

        return stats;
    }
}
