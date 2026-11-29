using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalBusinessDirectory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlanBenefitsProductImagesGalleryLayouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "allows_review_photos",
                table: "subscription_plans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "gallery_layouts",
                table: "subscription_plans",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "max_product_images",
                table: "subscription_plans",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "search_engine_visibility",
                table: "subscription_plans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "gallery_layout",
                table: "businesses",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "business_service_images",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    offering_id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    storage_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_business_service_images", x => x.id);
                    table.ForeignKey(
                        name: "fk_business_service_images_business_services_offering_id",
                        column: x => x.offering_id,
                        principalTable: "business_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_business_service_images_businesses_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_business_service_images_business_id",
                table: "business_service_images",
                column: "business_id");

            migrationBuilder.CreateIndex(
                name: "ix_business_service_images_offering_id",
                table: "business_service_images",
                column: "offering_id");

            // Beneficios de los planes sembrados: el gratuito queda sin ellos (valores por defecto).
            migrationBuilder.Sql("""
                UPDATE subscription_plans SET max_product_images = 1, allows_review_photos = TRUE, gallery_layouts = 2, search_engine_visibility = TRUE WHERE code = 'profesional';
                UPDATE subscription_plans SET max_product_images = 5, allows_review_photos = TRUE, gallery_layouts = 4, search_engine_visibility = TRUE WHERE code = 'premium';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "business_service_images");

            migrationBuilder.DropColumn(
                name: "allows_review_photos",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "gallery_layouts",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "max_product_images",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "search_engine_visibility",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "gallery_layout",
                table: "businesses");
        }
    }
}
