using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAreaIdToLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AreaId",
                table: "locations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_locations_AreaId",
                table: "locations",
                column: "AreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_locations_areas_AreaId",
                table: "locations",
                column: "AreaId",
                principalTable: "areas",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_locations_areas_AreaId",
                table: "locations");

            migrationBuilder.DropIndex(
                name: "IX_locations_AreaId",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "AreaId",
                table: "locations");
        }
    }
}
