using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PoliceInvestigationMVC.Migrations
{
    /// <inheritdoc />
    public partial class AddStationIdToInvestigation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StationId",
                table: "Investigations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Investigations_StationId",
                table: "Investigations",
                column: "StationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Investigations_PoliceStations_StationId",
                table: "Investigations",
                column: "StationId",
                principalTable: "PoliceStations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Investigations_PoliceStations_StationId",
                table: "Investigations");

            migrationBuilder.DropIndex(
                name: "IX_Investigations_StationId",
                table: "Investigations");

            migrationBuilder.DropColumn(
                name: "StationId",
                table: "Investigations");
        }
    }
}
