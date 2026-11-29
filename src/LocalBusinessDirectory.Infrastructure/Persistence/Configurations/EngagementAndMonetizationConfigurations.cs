using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Identity;
using LocalBusinessDirectory.Domain.Monetization;
using LocalBusinessDirectory.Domain.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalBusinessDirectory.Infrastructure.Persistence.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.ToTable("reviews", t => t.HasCheckConstraint("ck_reviews_rating", "rating BETWEEN 1 AND 5"));
        b.Property(r => r.Comment).HasMaxLength(Review.MaxCommentLength).IsRequired();
        b.Property(r => r.ModerationNote).HasMaxLength(500);
        b.HasIndex(r => new { r.BusinessId, r.UserId }).IsUnique();
        b.HasIndex(r => new { r.BusinessId, r.Status, r.CreatedAt });
        b.HasIndex(r => r.UserId);
        b.HasOne(r => r.Business).WithMany().HasForeignKey(r => r.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReviewPhotoConfiguration : IEntityTypeConfiguration<ReviewPhoto>
{
    public void Configure(EntityTypeBuilder<ReviewPhoto> b)
    {
        b.ToTable("review_photos");
        b.Property(p => p.Id).ValueGeneratedNever();
        b.Property(p => p.StorageKey).HasMaxLength(300).IsRequired();
        b.Property(p => p.ContentType).HasMaxLength(50).IsRequired();
        b.HasIndex(p => p.ReviewId);
        b.HasIndex(p => new { p.BusinessId, p.CreatedAt });
        b.HasOne(p => p.Review).WithMany(r => r.Photos).HasForeignKey(p => p.ReviewId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Domain.Businesses.Business>().WithMany().HasForeignKey(p => p.BusinessId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> b)
    {
        b.ToTable("favorites");
        b.HasKey(f => new { f.UserId, f.BusinessId });
        b.HasIndex(f => f.BusinessId);
        b.HasOne(f => f.Business).WithMany().HasForeignKey(f => f.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> b)
    {
        b.ToTable("reports");
        b.Property(r => r.Details).HasMaxLength(1000);
        b.Property(r => r.ResolutionNote).HasMaxLength(500);
        b.HasIndex(r => new { r.Status, r.CreatedAt });
        b.HasIndex(r => new { r.ReporterId, r.BusinessId })
            .IsUnique()
            .HasFilter("status = 1 AND target_type = 1")
            .HasDatabaseName("ux_reports_open_business");
        b.HasIndex(r => new { r.ReporterId, r.ReviewId })
            .IsUnique()
            .HasFilter("status = 1 AND target_type = 2")
            .HasDatabaseName("ux_reports_open_review");
        b.HasOne(r => r.Business).WithMany().HasForeignKey(r => r.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.Review).WithMany().HasForeignKey(r => r.ReviewId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.Reporter).WithMany().HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(r => r.ResolvedById).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class OwnershipClaimConfiguration : IEntityTypeConfiguration<OwnershipClaim>
{
    public void Configure(EntityTypeBuilder<OwnershipClaim> b)
    {
        b.ToTable("ownership_claims");
        b.Property(c => c.Position).HasMaxLength(100).IsRequired();
        b.Property(c => c.ContactPhone).HasMaxLength(16).IsRequired();
        b.Property(c => c.Evidence).HasMaxLength(2000).IsRequired();
        b.Property(c => c.ReviewNote).HasMaxLength(500);
        b.HasIndex(c => new { c.BusinessId, c.ClaimantId }).IsUnique().HasFilter("status = 1").HasDatabaseName("ux_ownership_claims_pending");
        b.HasIndex(c => new { c.Status, c.CreatedAt });
        b.HasOne(c => c.Business).WithMany().HasForeignKey(c => c.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(c => c.Claimant).WithMany().HasForeignKey(c => c.ClaimantId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(c => c.ReviewedById).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlan> b)
    {
        b.ToTable("subscription_plans");
        b.Property(p => p.Code).HasMaxLength(30).IsRequired();
        b.Property(p => p.Name).HasMaxLength(60).IsRequired();
        b.Property(p => p.Description).HasMaxLength(300);
        b.Property(p => p.GalleryLayouts).HasDefaultValue(1);
        b.Property(p => p.MaxProductCategories).HasDefaultValue(0);
        b.HasIndex(p => p.Code).IsUnique();
        b.HasIndex(p => p.IsDefault).IsUnique().HasFilter("is_default");
    }
}

internal sealed class BusinessSubscriptionConfiguration : IEntityTypeConfiguration<BusinessSubscription>
{
    public void Configure(EntityTypeBuilder<BusinessSubscription> b)
    {
        b.ToTable("business_subscriptions");
        b.HasIndex(s => new { s.BusinessId, s.Status });
        b.HasIndex(s => new { s.Status, s.EndsAt });
        b.HasIndex(s => s.OrderId).IsUnique();
        b.HasOne(s => s.Business).WithMany().HasForeignKey(s => s.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(s => s.Plan).WithMany().HasForeignKey(s => s.PlanId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.Order).WithMany().HasForeignKey(s => s.OrderId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class FeaturedOfferConfiguration : IEntityTypeConfiguration<FeaturedOffer>
{
    public void Configure(EntityTypeBuilder<FeaturedOffer> b)
    {
        b.ToTable("featured_offers");
        b.Property(o => o.Name).HasMaxLength(80).IsRequired();
    }
}

internal sealed class FeaturedListingConfiguration : IEntityTypeConfiguration<FeaturedListing>
{
    public void Configure(EntityTypeBuilder<FeaturedListing> b)
    {
        b.ToTable("featured_listings");
        b.Property(f => f.DepartmentCode).HasMaxLength(2);
        b.Property(f => f.MunicipalityCode).HasMaxLength(5);
        b.HasIndex(f => new { f.Status, f.EndsAt });
        b.HasIndex(f => new { f.BusinessId, f.Scope });
        b.HasIndex(f => f.OrderId).IsUnique();
        b.HasOne(f => f.Business).WithMany().HasForeignKey(f => f.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(f => f.Offer).WithMany().HasForeignKey(f => f.OfferId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(f => f.Order).WithMany().HasForeignKey(f => f.OrderId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AdCampaignConfiguration : IEntityTypeConfiguration<AdCampaign>
{
    public void Configure(EntityTypeBuilder<AdCampaign> b)
    {
        b.ToTable("ad_campaigns");
        b.Property(a => a.AdvertiserName).HasMaxLength(120).IsRequired();
        b.Property(a => a.Title).HasMaxLength(80).IsRequired();
        b.Property(a => a.Body).HasMaxLength(200);
        b.Property(a => a.ImageKey).HasMaxLength(200);
        b.Property(a => a.TargetUrl).HasMaxLength(300).IsRequired();
        b.Property(a => a.DepartmentCode).HasMaxLength(2);
        b.HasIndex(a => new { a.Slot, a.Status, a.StartsAt, a.EndsAt });
        b.HasOne(a => a.AdvertiserBusiness).WithMany().HasForeignKey(a => a.AdvertiserBusinessId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(a => a.Category).WithMany().HasForeignKey(a => a.CategoryId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(a => a.Order).WithMany().HasForeignKey(a => a.OrderId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne<Domain.Geography.Department>().WithMany().HasForeignKey(a => a.DepartmentCode).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class BillingOrderConfiguration : IEntityTypeConfiguration<BillingOrder>
{
    public void Configure(EntityTypeBuilder<BillingOrder> b)
    {
        b.Property(x => x.RowVersion).IsRowVersion();
        b.ToTable("billing_orders", t => t.HasCheckConstraint("ck_billing_orders_amount", "amount_cop >= 0"));
        b.Property(o => o.Number).HasDefaultValueSql("nextval('billing_order_numbers')").ValueGeneratedOnAdd();
        b.HasIndex(o => o.Number).IsUnique();
        b.Property(o => o.Description).HasMaxLength(300).IsRequired();
        b.Property(o => o.PaymentReference).HasMaxLength(100);
        b.Property(o => o.Notes).HasMaxLength(500);
        b.Ignore(o => o.DisplayNumber);
        b.HasIndex(o => new { o.Status, o.CreatedAt });
        b.HasIndex(o => o.UserId);
        b.HasOne(o => o.Business).WithMany().HasForeignKey(o => o.BusinessId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne<User>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(o => o.ConfirmedById).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class BusinessEventConfiguration : IEntityTypeConfiguration<BusinessEvent>
{
    public void Configure(EntityTypeBuilder<BusinessEvent> b)
    {
        b.ToTable("business_events");
        b.Property(e => e.VisitorHash).HasMaxLength(64).IsRequired();
        b.HasIndex(e => new { e.BusinessId, e.OccurredAt });
        b.HasIndex(e => new { e.Type, e.OccurredAt });
        b.HasOne<Domain.Businesses.Business>().WithMany().HasForeignKey(e => e.BusinessId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class EmailMessageConfiguration : IEntityTypeConfiguration<EmailMessage>
{
    public void Configure(EntityTypeBuilder<EmailMessage> b)
    {
        b.ToTable("email_messages");
        b.Property(e => e.ToAddress).HasMaxLength(254).IsRequired();
        b.Property(e => e.Subject).HasMaxLength(200).IsRequired();
        b.Property(e => e.LastError).HasMaxLength(2000);
        b.HasIndex(e => new { e.Status, e.NextAttemptAt });
    }
}
