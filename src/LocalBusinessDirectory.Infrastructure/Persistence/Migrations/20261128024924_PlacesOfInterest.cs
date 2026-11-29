using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalBusinessDirectory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlacesOfInterest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "kind",
                table: "businesses",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "place_profiles",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    history = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    visitor_info = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: true),
                    admission = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    suggested_duration = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    best_time_to_visit = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    accessibility = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    features = table.Column<List<string>>(type: "text[]", nullable: false),
                    seo_title = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: true),
                    seo_description = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_place_profiles", x => x.business_id);
                    table.ForeignKey(
                        name: "fk_place_profiles_businesses_id",
                        column: x => x.business_id,
                        principalTable: "businesses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_businesses_kind_status",
                table: "businesses",
                columns: new[] { "kind", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_place_profiles_type",
                table: "place_profiles",
                column: "type");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "place_profiles");

            migrationBuilder.DropIndex(
                name: "ix_businesses_kind_status",
                table: "businesses");

            migrationBuilder.DropColumn(
                name: "kind",
                table: "businesses");
        }
    }
}
