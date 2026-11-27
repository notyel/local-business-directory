using LocalBusinessDirectory.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalBusinessDirectory.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.Property(u => u.Email).HasMaxLength(254).IsRequired();
        b.Property(u => u.NormalizedEmail).HasMaxLength(254).IsRequired();
        b.HasIndex(u => u.NormalizedEmail).IsUnique();
        b.Property(u => u.DisplayName).HasMaxLength(80).IsRequired();
        b.Property(u => u.SecurityStamp).HasMaxLength(64).IsRequired();
        b.HasIndex(u => u.Status);
        b.Ignore(u => u.IsEmailVerified);
        b.HasOne(u => u.Password).WithOne(p => p.User).HasForeignKey<PasswordCredential>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(u => u.ExternalLogins).WithOne(l => l.User).HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(u => u.Roles).WithOne(r => r.User).HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(u => u.Sessions).WithOne(s => s.User).HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PasswordCredentialConfiguration : IEntityTypeConfiguration<PasswordCredential>
{
    public void Configure(EntityTypeBuilder<PasswordCredential> b)
    {
        b.ToTable("password_credentials");
        b.HasKey(p => p.UserId);
        b.Property(p => p.PasswordHash).HasMaxLength(512).IsRequired();
    }
}

internal sealed class ExternalLoginConfiguration : IEntityTypeConfiguration<ExternalLogin>
{
    public void Configure(EntityTypeBuilder<ExternalLogin> b)
    {
        b.ToTable("external_logins");
        b.Property(l => l.Provider).HasMaxLength(40).IsRequired();
        b.Property(l => l.ProviderKey).HasMaxLength(256).IsRequired();
        b.Property(l => l.ProviderEmail).HasMaxLength(254);
        b.HasIndex(l => new { l.Provider, l.ProviderKey }).IsUnique();
        b.HasIndex(l => l.UserId);
    }
}

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> b)
    {
        b.ToTable("user_sessions");
        b.Property(s => s.IpAddress).HasMaxLength(64);
        b.Property(s => s.UserAgent).HasMaxLength(512);
        b.Property(s => s.AuthMethod).HasMaxLength(40).IsRequired();
        b.Property(s => s.RevokedReason).HasMaxLength(60);
        b.HasIndex(s => new { s.UserId, s.RevokedAt });
        b.HasIndex(s => s.ExpiresAt);
    }
}

internal sealed class UserTokenConfiguration : IEntityTypeConfiguration<UserToken>
{
    public void Configure(EntityTypeBuilder<UserToken> b)
    {
        b.ToTable("user_tokens");
        b.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
        b.HasIndex(t => t.TokenHash).IsUnique();
        b.HasIndex(t => new { t.UserId, t.Purpose });
        b.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("roles");
        b.Property(r => r.Name).HasMaxLength(40).IsRequired();
        b.HasIndex(r => r.Name).IsUnique();
        b.HasData(new Role { Id = 1, Name = RoleNames.Admin });
    }
}

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.ToTable("user_roles");
        b.HasKey(r => new { r.UserId, r.RoleId });
        b.HasOne(r => r.Role).WithMany().HasForeignKey(r => r.RoleId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class LoginAttemptConfiguration : IEntityTypeConfiguration<LoginAttempt>
{
    public void Configure(EntityTypeBuilder<LoginAttempt> b)
    {
        b.ToTable("login_attempts");
        b.Property(a => a.NormalizedEmail).HasMaxLength(254).IsRequired();
        b.Property(a => a.IpAddress).HasMaxLength(64);
        b.Property(a => a.FailureReason).HasMaxLength(40);
        b.HasIndex(a => new { a.NormalizedEmail, a.OccurredAt });
        b.HasIndex(a => a.OccurredAt);
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs");
        b.Property(a => a.Action).HasMaxLength(60).IsRequired();
        b.Property(a => a.EntityType).HasMaxLength(60).IsRequired();
        b.Property(a => a.EntityId).HasMaxLength(100);
        b.Property(a => a.Details).HasColumnType("jsonb");
        b.Property(a => a.IpAddress).HasMaxLength(64);
        b.HasIndex(a => a.OccurredAt);
        b.HasIndex(a => new { a.EntityType, a.EntityId });
    }
}
