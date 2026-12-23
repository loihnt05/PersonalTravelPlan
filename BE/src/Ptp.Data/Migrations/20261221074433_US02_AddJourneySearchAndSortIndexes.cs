using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ptp.Data.Migrations
{
    /// <inheritdoc />
    public partial class US02_AddJourneySearchAndSortIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Journeys_Amount",
                table: "Journeys",
                column: "Amount");

            migrationBuilder.CreateIndex(
                name: "IX_Journeys_EndDate",
                table: "Journeys",
                column: "EndDate");

            migrationBuilder.CreateIndex(
                name: "IX_Journeys_StartDate",
                table: "Journeys",
                column: "StartDate");

            migrationBuilder.CreateIndex(
                name: "IX_Journeys_Status",
                table: "Journeys",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Countries_NameEn",
                table: "Countries",
                column: "NameEn");

            migrationBuilder.CreateIndex(
                name: "IX_Countries_NameFr",
                table: "Countries",
                column: "NameFr");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Journeys_Amount",
                table: "Journeys");

            migrationBuilder.DropIndex(
                name: "IX_Journeys_EndDate",
                table: "Journeys");

            migrationBuilder.DropIndex(
                name: "IX_Journeys_StartDate",
                table: "Journeys");

            migrationBuilder.DropIndex(
                name: "IX_Journeys_Status",
                table: "Journeys");

            migrationBuilder.DropIndex(
                name: "IX_Countries_NameEn",
                table: "Countries");

            migrationBuilder.DropIndex(
                name: "IX_Countries_NameFr",
                table: "Countries");
        }
    }
}
