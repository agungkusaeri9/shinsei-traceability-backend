using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLocationIdFromPartAcceptance_AddLocationIdToWhStockIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "wh_stock_ins",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_wh_stock_ins_LocationId",
                table: "wh_stock_ins",
                column: "LocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_wh_stock_ins_locations_LocationId",
                table: "wh_stock_ins",
                column: "LocationId",
                principalTable: "locations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_wh_stock_ins_locations_LocationId",
                table: "wh_stock_ins");

            migrationBuilder.DropIndex(
                name: "IX_wh_stock_ins_LocationId",
                table: "wh_stock_ins");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "wh_stock_ins");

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
    }
}
