using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace LocalBusinessDirectory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BlogIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "blog_authors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    job_title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    bio = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    image = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    links_json = table.Column<string>(type: "jsonb", nullable: false),
                    content_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blog_authors", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "blog_categories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blog_categories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "blog_tags",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blog_tags", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "blog_posts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    source_path = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    content_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    published_on = table.Column<DateOnly>(type: "date", nullable: false),
                    updated_on = table.Column<DateOnly>(type: "date", nullable: true),
                    update_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    author_id = table.Column<Guid>(type: "uuid", nullable: true),
                    author_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    hero_image = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    thumbnail_image = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    image_alt = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    hide_cta = table.Column<bool>(type: "boolean", nullable: false),
                    markdown = table.Column<string>(type: "text", nullable: false),
                    html = table.Column<string>(type: "text", nullable: false),
                    plain_text = table.Column<string>(type: "text", nullable: false),
                    search_keywords = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    toc_json = table.Column<string>(type: "jsonb", nullable: false),
                    word_count = table.Column<int>(type: "integer", nullable: false),
                    reading_minutes = table.Column<int>(type: "integer", nullable: false),
                    has_code = table.Column<bool>(type: "boolean", nullable: false),
                    indexed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    search_vector = table.Column<NpgsqlTsVector>(type: "tsvector", nullable: true, computedColumnSql: "setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(title, ''))), 'A') || setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(description, '') || ' ' || coalesce(search_keywords, ''))), 'B') || setweight(to_tsvector('spanish'::regconfig, public.f_unaccent(coalesce(plain_text, ''))), 'C')", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blog_posts", x => x.id);
                    table.ForeignKey(
                        name: "fk_blog_posts_blog_authors_author_id",
                        column: x => x.author_id,
                        principalTable: "blog_authors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_blog_posts_blog_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "blog_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "blog_post_tags",
                columns: table => new
                {
                    post_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tag_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blog_post_tags", x => new { x.post_id, x.tag_id });
                    table.ForeignKey(
                        name: "fk_blog_post_tags_blog_posts_post_id",
                        column: x => x.post_id,
                        principalTable: "blog_posts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_blog_post_tags_blog_tags_tag_id",
                        column: x => x.tag_id,
                        principalTable: "blog_tags",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_blog_authors_name",
                table: "blog_authors",
                column: "name");

            migrationBuilder.CreateIndex(
                name: "ix_blog_authors_slug",
                table: "blog_authors",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_blog_categories_slug",
                table: "blog_categories",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_blog_post_tags_tag_id",
                table: "blog_post_tags",
                column: "tag_id");

            migrationBuilder.CreateIndex(
                name: "ix_blog_posts_author_id_published_on",
                table: "blog_posts",
                columns: new[] { "author_id", "published_on" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_blog_posts_category_id_published_on",
                table: "blog_posts",
                columns: new[] { "category_id", "published_on" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_blog_posts_published_on",
                table: "blog_posts",
                column: "published_on",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_blog_posts_search_vector",
                table: "blog_posts",
                column: "search_vector")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_blog_posts_slug",
                table: "blog_posts",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_blog_posts_source_path",
                table: "blog_posts",
                column: "source_path",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_blog_tags_slug",
                table: "blog_tags",
                column: "slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "blog_post_tags");

            migrationBuilder.DropTable(
                name: "blog_posts");

            migrationBuilder.DropTable(
                name: "blog_tags");

            migrationBuilder.DropTable(
                name: "blog_authors");

            migrationBuilder.DropTable(
                name: "blog_categories");
        }
    }
}
