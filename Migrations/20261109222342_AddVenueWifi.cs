using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoWorkingHub.Migrations
{
    /// <inheritdoc />
    public partial class AddVenueWifi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WifiName",
                table: "Venues",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WifiPassword",
                table: "Venues",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WifiSpeedMbps",
                table: "Venues",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WifiName",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "WifiPassword",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "WifiSpeedMbps",
                table: "Venues");
        }
    }
}
