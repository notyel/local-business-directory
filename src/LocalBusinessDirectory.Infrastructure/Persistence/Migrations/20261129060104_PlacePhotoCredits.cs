using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalBusinessDirectory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlacePhotoCredits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "credit",
                table: "business_images",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source_url",
                table: "business_images",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "credit",
                table: "business_images");

            migrationBuilder.DropColumn(
                name: "source_url",
                table: "business_images");
        }
    }
}
