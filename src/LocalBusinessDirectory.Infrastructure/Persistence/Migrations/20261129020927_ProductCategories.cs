using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalBusinessDirectory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProductCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "max_product_categories",
                table: "subscription_plans",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "category_id",
                table: "business_services",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "business_service_categories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_business_service_categories", x => x.id);
                    table.ForeignKey(
                        name: "fk_business_service_categories_businesses_business_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_business_services_category_id",
                table: "business_services",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_business_service_categories_business_id_sort_order",
                table: "business_service_categories",
                columns: new[] { "business_id", "sort_order" });

            migrationBuilder.AddForeignKey(
                name: "fk_business_services_offering_categories_category_id",
                table: "business_services",
                column: "category_id",
                principalTable: "business_service_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            // Beneficio nuevo en los planes de pago ya creados.
            migrationBuilder.Sql("UPDATE subscription_plans SET max_product_categories = 15 WHERE code = 'profesional';");
            migrationBuilder.Sql("UPDATE subscription_plans SET max_product_categories = 50 WHERE code = 'premium';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_business_services_offering_categories_category_id",
                table: "business_services");

            migrationBuilder.DropTable(
                name: "business_service_categories");

            migrationBuilder.DropIndex(
                name: "ix_business_services_category_id",
                table: "business_services");

            migrationBuilder.DropColumn(
                name: "max_product_categories",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "category_id",
                table: "business_services");
        }
    }
}
