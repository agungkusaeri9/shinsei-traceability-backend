using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPartLocationOneToOne : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "parts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_parts_LocationId",
                table: "parts",
                column: "LocationId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_parts_locations_LocationId",
                table: "parts",
                column: "LocationId",
                principalTable: "locations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_parts_locations_LocationId",
                table: "parts");

            migrationBuilder.DropIndex(
                name: "IX_parts_LocationId",
                table: "parts");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "parts");
        }
    }
}
