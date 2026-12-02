using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoWorkingHub.Migrations
{
    /// <inheritdoc />
    public partial class AddPackagePrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PackagePrices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    Months = table.Column<int>(type: "integer", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PackagePrices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PackagePrices_Packages_PackageId",
                        column: x => x.PackageId,
                        principalTable: "Packages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PackagePrices_PackageId_Months",
                table: "PackagePrices",
                columns: new[] { "PackageId", "Months" },
                unique: true);

            // Each old package becomes one month option
            migrationBuilder.Sql(
                "INSERT INTO \"PackagePrices\" (\"Id\", \"PackageId\", \"Months\", \"Price\") " +
                "SELECT gen_random_uuid(), \"Id\", \"DurationMonths\", \"Price\" FROM \"Packages\"");

            migrationBuilder.DropColumn(
                name: "DurationMonths",
                table: "Packages");

            migrationBuilder.DropColumn(
                name: "Price",
                table: "Packages");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DurationMonths",
                table: "Packages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "Packages",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // The shortest month option goes back to the package
            migrationBuilder.Sql(
                "UPDATE \"Packages\" p SET \"DurationMonths\" = x.\"Months\", \"Price\" = x.\"Price\" " +
                "FROM (SELECT DISTINCT ON (\"PackageId\") \"PackageId\", \"Months\", \"Price\" FROM \"PackagePrices\" " +
                "ORDER BY \"PackageId\", \"Months\") x WHERE x.\"PackageId\" = p.\"Id\"");

            migrationBuilder.DropTable(
                name: "PackagePrices");
        }
    }
}
