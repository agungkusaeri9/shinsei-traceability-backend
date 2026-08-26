using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationIdToPartAcceptance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "part_acceptances",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_part_acceptances_LocationId",
                table: "part_acceptances",
                column: "LocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_part_acceptances_locations_LocationId",
                table: "part_acceptances",
                column: "LocationId",
                principalTable: "locations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_acceptances_locations_LocationId",
                table: "part_acceptances");

            migrationBuilder.DropIndex(
                name: "IX_part_acceptances_LocationId",
                table: "part_acceptances");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "part_acceptances");
        }
    }
}
