using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Catalog;
using LocalBusinessDirectory.Domain.Geography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;

namespace LocalBusinessDirectory.Infrastructure.Persistence.Configurations;

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable("departments");
        b.HasKey(d => d.Code);
        b.Property(d => d.Code).HasMaxLength(2);
        b.Property(d => d.Name).HasMaxLength(100).IsRequired();
        b.Property(d => d.Slug).HasMaxLength(100).IsRequired();
        b.HasIndex(d => d.Slug).IsUnique();
        b.Property(d => d.Location).HasColumnType("geography (point, 4326)").IsRequired();
        b.HasMany(d => d.Municipalities).WithOne(m => m.Department).HasForeignKey(m => m.DepartmentCode).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MunicipalityConfiguration : IEntityTypeConfiguration<Municipality>
{
    public void Configure(EntityTypeBuilder<Municipality> b)
    {
        b.ToTable("municipalities");
        b.HasKey(m => m.Code);
        b.Property(m => m.Code).HasMaxLength(5);
        b.Property(m => m.DepartmentCode).HasMaxLength(2);
        b.Property(m => m.Name).HasMaxLength(100).IsRequired();
        b.Property(m => m.Slug).HasMaxLength(100).IsRequired();
        b.Property(m => m.Kind).HasMaxLength(40).IsRequired();
        b.HasIndex(m => new { m.DepartmentCode, m.Slug }).IsUnique();
        b.Property(m => m.Location).HasColumnType("geography (point, 4326)").IsRequired();
        b.HasIndex(m => m.Location).HasMethod("gist");
    }
}

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("categories");
        b.Property(c => c.Name).HasMaxLength(80).IsRequired();
        b.Property(c => c.Slug).HasMaxLength(80).IsRequired();
        b.Property(c => c.Description).HasMaxLength(300);
        b.Property(c => c.Icon).HasMaxLength(40).IsRequired();
        b.HasIndex(c => c.Slug).IsUnique();
        b.HasIndex(c => new { c.ParentId, c.Name }).IsUnique();
        b.HasOne(c => c.Parent).WithMany(c => c.Children).HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BusinessConfiguration : IEntityTypeConfiguration<Business>
{
    public const string SearchVectorProperty = "SearchVector";

    public void Configure(EntityTypeBuilder<Business> b)
    {
        b.Property(x => x.RowVersion).IsRowVersion();
        b.ToTable("businesses", t => t.HasCheckConstraint("ck_businesses_rating", "rating_average >= 0 AND rating_average <= 5"));
        b.HasQueryFilter(x => !x.IsDeleted);

        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.NormalizedName).HasMaxLength(120).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(120).IsRequired();
        b.Property(x => x.ShortDescription).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(4000);
        b.Property(x => x.SearchKeywords).HasMaxLength(4000).IsRequired();
        b.Property(x => x.MunicipalityCode).HasMaxLength(5).IsRequired();
        b.Property(x => x.Address).HasMaxLength(200).IsRequired();
        b.Property(x => x.Neighborhood).HasMaxLength(100);
        b.Property(x => x.Location).HasColumnType("geography (point, 4326)").IsRequired();
        b.Property(x => x.Phone).HasMaxLength(16);
        b.Property(x => x.WhatsApp).HasMaxLength(16);
        b.Property(x => x.Email).HasMaxLength(254);
        foreach (var url in new[] { nameof(Business.Website), nameof(Business.FacebookUrl), nameof(Business.InstagramUrl), nameof(Business.TikTokUrl), nameof(Business.XUrl), nameof(Business.YouTubeUrl) })
        {
            b.Property<string?>(url).HasMaxLength(300);
        }

        b.Property(x => x.LogoKey).HasMaxLength(200);
        b.Property(x => x.CoverKey).HasMaxLength(200);
        b.Property(x => x.StatusReason).HasMaxLength(500);
        b.Property(x => x.RatingAverage).HasPrecision(3, 2);
        b.Property(x => x.Kind).HasConversion<int>().IsRequired();
        b.Property(x => x.GalleryLayout).HasConversion<int>().HasDefaultValue(GalleryLayout.Grid);
        b.Ignore(x => x.Latitude);
        b.Ignore(x => x.Longitude);
        b.Ignore(x => x.IsPlace);

        b.OwnsOne(x => x.Place, p =>
        {
            p.ToTable("place_profiles");
            p.WithOwner().HasForeignKey(x => x.BusinessId);
            p.HasKey(x => x.BusinessId);
            p.Property(x => x.BusinessId).HasColumnName("business_id");
            p.Property(x => x.Type).HasConversion<int>();
            p.Property(x => x.History).HasMaxLength(8000);
            p.Property(x => x.VisitorInfo).HasMaxLength(3000);
            p.Property(x => x.Admission).HasMaxLength(500);
            p.Property(x => x.SuggestedDuration).HasMaxLength(60);
            p.Property(x => x.BestTimeToVisit).HasMaxLength(200);
            p.Property(x => x.Accessibility).HasMaxLength(1000);
            p.Property(x => x.Features).HasColumnType("text[]");
            p.Property(x => x.SeoTitle).HasMaxLength(70);
            p.Property(x => x.SeoDescription).HasMaxLength(160);
            p.HasIndex(x => x.Type);
        });

        b.Property<NpgsqlTsVector>(SearchVectorProperty)
            .HasColumnName("search_vector")
            .HasComputedColumnSql(
                "setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(name, ''))), 'A') || " +
                "setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(short_description, '') || ' ' || coalesce(search_keywords, ''))), 'B') || " +
                "setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(description, ''))), 'C')",
                stored: true);

        b.HasIndex(x => x.Slug).IsUnique();
        b.HasIndex(x => x.Location).HasMethod("gist");
        b.HasIndex(SearchVectorProperty).HasMethod("gin");
        b.HasIndex(x => x.NormalizedName).HasMethod("gin").HasOperators("gin_trgm_ops");
        b.HasIndex(x => new { x.Status, x.MunicipalityCode });
        b.HasIndex(x => new { x.Kind, x.Status });
        b.HasIndex(x => x.PrimaryCategoryId);
        b.HasIndex(x => x.OwnerId);
        b.HasIndex(x => x.Phone);
        b.HasIndex(x => x.WhatsApp);

        b.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.PrimaryCategory).WithMany().HasForeignKey(x => x.PrimaryCategoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Municipality).WithMany().HasForeignKey(x => x.MunicipalityCode).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.SecondaryCategories).WithOne().HasForeignKey(c => c.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Hours).WithOne().HasForeignKey(h => h.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.HourExceptions).WithOne().HasForeignKey(h => h.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Services).WithOne().HasForeignKey(s => s.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.OfferingCategories).WithOne().HasForeignKey(c => c.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Images).WithOne().HasForeignKey(i => i.BusinessId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BusinessCategoryConfiguration : IEntityTypeConfiguration<BusinessCategory>
{
    public void Configure(EntityTypeBuilder<BusinessCategory> b)
    {
        b.ToTable("business_categories");
        b.HasKey(x => new { x.BusinessId, x.CategoryId });
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.CategoryId);
    }
}

internal sealed class BusinessSlugHistoryConfiguration : IEntityTypeConfiguration<BusinessSlugHistory>
{
    public void Configure(EntityTypeBuilder<BusinessSlugHistory> b)
    {
        b.ToTable("business_slug_history");
        b.HasKey(x => x.OldSlug);
        b.Property(x => x.OldSlug).HasMaxLength(120);
        b.HasIndex(x => x.BusinessId);
        b.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BusinessHourConfiguration : IEntityTypeConfiguration<BusinessHour>
{
    public void Configure(EntityTypeBuilder<BusinessHour> b)
    {
        b.ToTable("business_hours");
        b.HasIndex(x => new { x.BusinessId, x.Day });
    }
}

internal sealed class BusinessHourExceptionConfiguration : IEntityTypeConfiguration<BusinessHourException>
{
    public void Configure(EntityTypeBuilder<BusinessHourException> b)
    {
        b.ToTable("business_hour_exceptions");
        b.Property(x => x.Note).HasMaxLength(120);
        b.HasIndex(x => new { x.BusinessId, x.Date }).IsUnique();
    }
}

internal sealed class BusinessOfferingConfiguration : IEntityTypeConfiguration<BusinessOffering>
{
    public void Configure(EntityTypeBuilder<BusinessOffering> b)
    {
        b.ToTable("business_services");
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => x.BusinessId);
        b.HasMany(x => x.Images).WithOne().HasForeignKey(i => i.OfferingId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<OfferingCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(x => x.CategoryId);
    }
}

internal sealed class OfferingCategoryConfiguration : IEntityTypeConfiguration<OfferingCategory>
{
    public void Configure(EntityTypeBuilder<OfferingCategory> b)
    {
        b.ToTable("business_service_categories");
        b.Property(x => x.Name).HasMaxLength(OfferingCategory.NameMaxLength).IsRequired();
        b.HasIndex(x => new { x.BusinessId, x.SortOrder });
    }
}

internal sealed class OfferingImageConfiguration : IEntityTypeConfiguration<OfferingImage>
{
    public void Configure(EntityTypeBuilder<OfferingImage> b)
    {
        b.ToTable("business_service_images");
        b.Property(x => x.StorageKey).HasMaxLength(200).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(40).IsRequired();
        b.HasIndex(x => x.OfferingId);
        b.HasIndex(x => x.BusinessId);
        b.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BusinessImageConfiguration : IEntityTypeConfiguration<BusinessImage>
{
    public void Configure(EntityTypeBuilder<BusinessImage> b)
    {
        b.ToTable("business_images");
        b.Property(x => x.StorageKey).HasMaxLength(200).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(40).IsRequired();
        b.Property(x => x.Caption).HasMaxLength(150);
        b.Property(x => x.Credit).HasMaxLength(BusinessImage.MaxCreditLength);
        b.Property(x => x.SourceUrl).HasMaxLength(BusinessImage.MaxSourceUrlLength);
        b.HasIndex(x => new { x.BusinessId, x.Kind });
    }
}
