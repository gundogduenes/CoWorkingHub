using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoWorkingHub.Migrations
{
    /// <inheritdoc />
    public partial class ChangePrivateOfficeHoursToCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PrivateOfficeHoursPerMonth",
                table: "Subscriptions",
                newName: "PrivateOfficeCount");

            migrationBuilder.RenameColumn(
                name: "PrivateOfficeHoursPerMonth",
                table: "Packages",
                newName: "PrivateOfficeCount");

            // Old office hours become one office; offices have no hourly price anymore
            migrationBuilder.Sql("UPDATE \"Packages\" SET \"PrivateOfficeCount\" = 1 WHERE \"PrivateOfficeCount\" > 0;");
            migrationBuilder.Sql("UPDATE \"Subscriptions\" SET \"PrivateOfficeCount\" = 1 WHERE \"PrivateOfficeCount\" > 0;");
            migrationBuilder.Sql("UPDATE \"Spaces\" SET \"HourlyPrice\" = 0, \"MinBookingHours\" = 1, \"MaxBookingHours\" = NULL WHERE \"Type\" = 3;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PrivateOfficeCount",
                table: "Subscriptions",
                newName: "PrivateOfficeHoursPerMonth");

            migrationBuilder.RenameColumn(
                name: "PrivateOfficeCount",
                table: "Packages",
                newName: "PrivateOfficeHoursPerMonth");
        }
    }
}
