using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAreaIdToPartAcceptance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AreaId",
                table: "part_acceptances",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_part_acceptances_AreaId",
                table: "part_acceptances",
                column: "AreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_part_acceptances_areas_AreaId",
                table: "part_acceptances",
                column: "AreaId",
                principalTable: "areas",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_acceptances_areas_AreaId",
                table: "part_acceptances");

            migrationBuilder.DropIndex(
                name: "IX_part_acceptances_AreaId",
                table: "part_acceptances");

            migrationBuilder.DropColumn(
                name: "AreaId",
                table: "part_acceptances");
        }
    }
}
