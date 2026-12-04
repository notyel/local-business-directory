using LocalBusinessDirectory.Domain.Content;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;

namespace LocalBusinessDirectory.Infrastructure.Persistence.Configurations;

internal sealed class BlogPostConfiguration : IEntityTypeConfiguration<BlogPost>
{
    public const string SearchVectorProperty = "SearchVector";

    public void Configure(EntityTypeBuilder<BlogPost> b)
    {
        b.ToTable("blog_posts");
        b.Property(p => p.Slug).HasMaxLength(BlogPost.MaxSlugLength).IsRequired();
        b.Property(p => p.SourcePath).HasMaxLength(300).IsRequired();
        b.Property(p => p.ContentHash).HasMaxLength(64).IsRequired();
        b.Property(p => p.Title).HasMaxLength(BlogPost.MaxTitleLength).IsRequired();
        b.Property(p => p.Description).HasMaxLength(BlogPost.MaxDescriptionLength).IsRequired();
        b.Property(p => p.UpdateNote).HasMaxLength(500);
        b.Property(p => p.AuthorName).HasMaxLength(120).IsRequired();
        b.Property(p => p.HeroImage).HasMaxLength(500);
        b.Property(p => p.ThumbnailImage).HasMaxLength(500);
        b.Property(p => p.ImageAlt).HasMaxLength(300);
        b.Property(p => p.Markdown).IsRequired();
        b.Property(p => p.Html).IsRequired();
        b.Property(p => p.PlainText).IsRequired();
        b.Property(p => p.SearchKeywords).HasMaxLength(2000).IsRequired();
        b.Property(p => p.TocJson).HasColumnType("jsonb").IsRequired();
        b.Ignore(p => p.WasUpdated);
        b.Ignore(p => p.LastModified);

        // Mismo esquema que la búsqueda de negocios: sin tildes y con raíces en español, título con más peso.
        b.Property<NpgsqlTsVector>(SearchVectorProperty)
            .HasColumnName("search_vector")
            .HasComputedColumnSql(
                "setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(title, ''))), 'A') || " +
                "setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(description, '') || ' ' || coalesce(search_keywords, ''))), 'B') || " +
                "setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(plain_text, ''))), 'C')",
                stored: true);

        b.HasIndex(p => p.Slug).IsUnique();
        b.HasIndex(p => p.SourcePath).IsUnique();
        b.HasIndex(p => p.PublishedOn).IsDescending();
        b.HasIndex(p => new { p.CategoryId, p.PublishedOn }).IsDescending(false, true);
        b.HasIndex(p => new { p.AuthorId, p.PublishedOn }).IsDescending(false, true);
        b.HasIndex(SearchVectorProperty).HasMethod("gin");

        b.HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(p => p.Author).WithMany().HasForeignKey(p => p.AuthorId).OnDelete(DeleteBehavior.SetNull);
        b.HasMany(p => p.Tags).WithOne().HasForeignKey(t => t.PostId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BlogCategoryConfiguration : IEntityTypeConfiguration<BlogCategory>
{
    public void Configure(EntityTypeBuilder<BlogCategory> b)
    {
        b.ToTable("blog_categories");
        b.Property(c => c.Slug).HasMaxLength(100).IsRequired();
        b.Property(c => c.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(c => c.Slug).IsUnique();
    }
}

internal sealed class BlogTagConfiguration : IEntityTypeConfiguration<BlogTag>
{
    public void Configure(EntityTypeBuilder<BlogTag> b)
    {
        b.ToTable("blog_tags");
        b.Property(t => t.Slug).HasMaxLength(100).IsRequired();
        b.Property(t => t.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(t => t.Slug).IsUnique();
    }
}

internal sealed class BlogPostTagConfiguration : IEntityTypeConfiguration<BlogPostTag>
{
    public void Configure(EntityTypeBuilder<BlogPostTag> b)
    {
        b.ToTable("blog_post_tags");
        b.HasKey(t => new { t.PostId, t.TagId });
        // Consultas por etiqueta y "relacionados por etiquetas en común".
        b.HasIndex(t => t.TagId);
        b.HasOne(t => t.Tag).WithMany().HasForeignKey(t => t.TagId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BlogAuthorConfiguration : IEntityTypeConfiguration<BlogAuthor>
{
    public void Configure(EntityTypeBuilder<BlogAuthor> b)
    {
        b.ToTable("blog_authors");
        b.Property(a => a.Slug).HasMaxLength(100).IsRequired();
        b.Property(a => a.Name).HasMaxLength(120).IsRequired();
        b.Property(a => a.JobTitle).HasMaxLength(150).IsRequired();
        b.Property(a => a.Bio).HasMaxLength(2000).IsRequired();
        b.Property(a => a.Image).HasMaxLength(500);
        b.Property(a => a.LinksJson).HasColumnType("jsonb").IsRequired();
        b.Property(a => a.ContentHash).HasMaxLength(64).IsRequired();
        b.HasIndex(a => a.Slug).IsUnique();
        b.HasIndex(a => a.Name);
    }
}
