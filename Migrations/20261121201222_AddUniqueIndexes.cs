using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoWorkingHub.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkingHours_VenueId",
                table: "WorkingHours");

            migrationBuilder.DropIndex(
                name: "IX_VenueStaff_VenueId",
                table: "VenueStaff");

            migrationBuilder.DropIndex(
                name: "IX_CompanyMemberships_UserId",
                table: "CompanyMemberships");

            migrationBuilder.CreateIndex(
                name: "IX_WorkingHours_VenueId_DayOfWeek",
                table: "WorkingHours",
                columns: new[] { "VenueId", "DayOfWeek" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VenueStaff_VenueId_UserId",
                table: "VenueStaff",
                columns: new[] { "VenueId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMemberships_UserId",
                table: "CompanyMemberships",
                column: "UserId",
                unique: true,
                filter: "\"EndedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkingHours_VenueId_DayOfWeek",
                table: "WorkingHours");

            migrationBuilder.DropIndex(
                name: "IX_VenueStaff_VenueId_UserId",
                table: "VenueStaff");

            migrationBuilder.DropIndex(
                name: "IX_Users_Email",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_CompanyMemberships_UserId",
                table: "CompanyMemberships");

            migrationBuilder.CreateIndex(
                name: "IX_WorkingHours_VenueId",
                table: "WorkingHours",
                column: "VenueId");

            migrationBuilder.CreateIndex(
                name: "IX_VenueStaff_VenueId",
                table: "VenueStaff",
                column: "VenueId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMemberships_UserId",
                table: "CompanyMemberships",
                column: "UserId");
        }
    }
}
