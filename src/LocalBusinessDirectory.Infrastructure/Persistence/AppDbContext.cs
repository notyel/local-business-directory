using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Domain.Operations;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LocalBusinessDirectory.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork, IDataProtectionKeyContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<PasswordCredential> PasswordCredentials => Set<PasswordCredential>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Municipality> Municipalities => Set<Municipality>();
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<BusinessCategory> BusinessCategories => Set<BusinessCategory>();
    public DbSet<BusinessSlugHistory> BusinessSlugHistory => Set<BusinessSlugHistory>();
    public DbSet<BusinessHour> BusinessHours => Set<BusinessHour>();
    public DbSet<BusinessHourException> BusinessHourExceptions => Set<BusinessHourException>();
    public DbSet<BusinessOffering> BusinessServices => Set<BusinessOffering>();
    public DbSet<BusinessImage> BusinessImages => Set<BusinessImage>();

    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<OwnershipClaim> OwnershipClaims => Set<OwnershipClaim>();

    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<BusinessSubscription> BusinessSubscriptions => Set<BusinessSubscription>();
    public DbSet<FeaturedOffer> FeaturedOffers => Set<FeaturedOffer>();
    public DbSet<FeaturedListing> FeaturedListings => Set<FeaturedListing>();
    public DbSet<AdCampaign> AdCampaigns => Set<AdCampaign>();
    public DbSet<BillingOrder> BillingOrders => Set<BillingOrder>();

    public DbSet<BusinessEvent> BusinessEvents => Set<BusinessEvent>();
    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) => await base.SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.HasSequence<long>("billing_order_numbers").StartsAt(1).IncrementsBy(1);
        modelBuilder.HasDbFunction(typeof(PgFunctions).GetMethod(nameof(PgFunctions.Unaccent))!).HasName("f_unaccent").HasSchema("public");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Los identificadores UUID v7 se generan en el dominio: las entidades nuevas alcanzadas por navegación
        // deben marcarse como agregadas (no como existentes).
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(t => typeof(Domain.Common.Entity).IsAssignableFrom(t.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Domain.Common.Entity.Id)).ValueGeneratedNever();
        }
    }
}

/// <summary>Funciones SQL de PostgreSQL mapeadas para LINQ.</summary>
public static class PgFunctions
{
    /// <summary>Envoltura inmutable de <c>unaccent</c> creada en la migración inicial.</summary>
    public static string Unaccent(string value) => throw new InvalidOperationException("Solo para consultas LINQ.");
}
