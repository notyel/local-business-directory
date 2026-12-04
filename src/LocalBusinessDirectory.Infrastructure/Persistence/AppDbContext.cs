using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Content;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Geography;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Infrastructure.Resources;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LocalBusinessDirectory.Infrastructure.Persistence;

/// <summary>Contexto de EF Core de la aplicación.</summary>
/// <param name="options">Opciones.</param>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork, IDataProtectionKeyContext
{
    /// <summary>Tabla de <see cref="User"/>.</summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>Tabla de <see cref="PasswordCredential"/>.</summary>
    public DbSet<PasswordCredential> PasswordCredentials => Set<PasswordCredential>();

    /// <summary>Tabla de <see cref="ExternalLogin"/>.</summary>
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();

    /// <summary>Tabla de <see cref="UserSession"/>.</summary>
    public DbSet<UserSession> UserSessions => Set<UserSession>();

    /// <summary>Tabla de <see cref="UserToken"/>.</summary>
    public DbSet<UserToken> UserTokens => Set<UserToken>();

    /// <summary>Tabla de <see cref="Role"/>.</summary>
    public DbSet<Role> Roles => Set<Role>();

    /// <summary>Tabla de <see cref="UserRole"/>.</summary>
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    /// <summary>Tabla de <see cref="LoginAttempt"/>.</summary>
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();

    /// <summary>Tabla de <see cref="AuditLog"/>.</summary>
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    /// <inheritdoc />
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <summary>Tabla de <see cref="Department"/>.</summary>
    public DbSet<Department> Departments => Set<Department>();

    /// <summary>Tabla de <see cref="Municipality"/>.</summary>
    public DbSet<Municipality> Municipalities => Set<Municipality>();

    /// <summary>Tabla de <see cref="Category"/>.</summary>
    public DbSet<Category> Categories => Set<Category>();

    /// <summary>Tabla de <see cref="Business"/>.</summary>
    public DbSet<Business> Businesses => Set<Business>();

    /// <summary>Tabla de <see cref="BusinessCategory"/>.</summary>
    public DbSet<BusinessCategory> BusinessCategories => Set<BusinessCategory>();

    /// <summary>Tabla de <see cref="BusinessSlugHistory"/>.</summary>
    public DbSet<BusinessSlugHistory> BusinessSlugHistory => Set<BusinessSlugHistory>();

    /// <summary>Tabla de <see cref="BusinessHour"/>.</summary>
    public DbSet<BusinessHour> BusinessHours => Set<BusinessHour>();

    /// <summary>Tabla de <see cref="BusinessHourException"/>.</summary>
    public DbSet<BusinessHourException> BusinessHourExceptions => Set<BusinessHourException>();

    /// <summary>Tabla de <see cref="BusinessOffering"/>.</summary>
    public DbSet<BusinessOffering> BusinessServices => Set<BusinessOffering>();

    /// <summary>Tabla de <see cref="BusinessImage"/>.</summary>
    public DbSet<BusinessImage> BusinessImages => Set<BusinessImage>();

    /// <summary>Tabla de <see cref="OfferingImage"/>.</summary>
    public DbSet<OfferingImage> OfferingImages => Set<OfferingImage>();

    /// <summary>Tabla de <see cref="OfferingCategory"/>.</summary>
    public DbSet<OfferingCategory> OfferingCategories => Set<OfferingCategory>();

    /// <summary>Tabla de <see cref="Review"/>.</summary>
    public DbSet<Review> Reviews => Set<Review>();

    /// <summary>Tabla de <see cref="ReviewPhoto"/>.</summary>
    public DbSet<ReviewPhoto> ReviewPhotos => Set<ReviewPhoto>();

    /// <summary>Tabla de <see cref="Favorite"/>.</summary>
    public DbSet<Favorite> Favorites => Set<Favorite>();

    /// <summary>Tabla de <see cref="Report"/>.</summary>
    public DbSet<Report> Reports => Set<Report>();

    /// <summary>Tabla de <see cref="OwnershipClaim"/>.</summary>
    public DbSet<OwnershipClaim> OwnershipClaims => Set<OwnershipClaim>();

    /// <summary>Tabla de <see cref="SubscriptionPlan"/>.</summary>
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();

    /// <summary>Tabla de <see cref="BusinessSubscription"/>.</summary>
    public DbSet<BusinessSubscription> BusinessSubscriptions => Set<BusinessSubscription>();

    /// <summary>Tabla de <see cref="FeaturedOffer"/>.</summary>
    public DbSet<FeaturedOffer> FeaturedOffers => Set<FeaturedOffer>();

    /// <summary>Tabla de <see cref="FeaturedListing"/>.</summary>
    public DbSet<FeaturedListing> FeaturedListings => Set<FeaturedListing>();

    /// <summary>Tabla de <see cref="AdCampaign"/>.</summary>
    public DbSet<AdCampaign> AdCampaigns => Set<AdCampaign>();

    /// <summary>Tabla de <see cref="BillingOrder"/>.</summary>
    public DbSet<BillingOrder> BillingOrders => Set<BillingOrder>();

    /// <summary>Tabla de <see cref="BlogPost"/>.</summary>
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();

    /// <summary>Tabla de <see cref="BlogCategory"/>.</summary>
    public DbSet<BlogCategory> BlogCategories => Set<BlogCategory>();

    /// <summary>Tabla de <see cref="BlogTag"/>.</summary>
    public DbSet<BlogTag> BlogTags => Set<BlogTag>();

    /// <summary>Tabla de <see cref="BlogPostTag"/>.</summary>
    public DbSet<BlogPostTag> BlogPostTags => Set<BlogPostTag>();

    /// <summary>Tabla de <see cref="BlogAuthor"/>.</summary>
    public DbSet<BlogAuthor> BlogAuthors => Set<BlogAuthor>();

    /// <summary>Tabla de <see cref="BusinessEvent"/>.</summary>
    public DbSet<BusinessEvent> BusinessEvents => Set<BusinessEvent>();

    /// <summary>Tabla de <see cref="EmailMessage"/>.</summary>
    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();

    /// <summary>
    /// Guarda los cambios traduciendo las violaciones de unicidad de PostgreSQL (23505) a
    /// <see cref="UniqueConstraintException"/>: así la capa de aplicación resuelve las carreras entre peticiones
    /// simultáneas (doble clic, dos pestañas, reintentos) sin depender de Npgsql.
    /// </summary>
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation } pg)
        {
            // Las entidades que causaron el conflicto se desprenden para que el contexto pueda seguir usándose.
            foreach (var entry in ex.Entries)
            {
                entry.State = EntityState.Detached;
            }

            throw new UniqueConstraintException(pg.ConstraintName, ex);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            foreach (var entry in ex.Entries)
            {
                entry.State = EntityState.Detached;
            }

            throw new ConcurrencyConflictException(ex);
        }
    }

    /// <inheritdoc />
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
    /// <param name="value">Valor.</param>
    /// <returns>El texto resultante.</returns>
    public static string Unaccent(string value) => throw new InvalidOperationException(ErrorMessages.SoloParaConsultasLINQ);
}
