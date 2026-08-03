using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_lines_LineId",
                table: "product_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_machines_MachineId",
                table: "product_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_products_lines_LineId",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "FK_products_machines_MachineId",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_products_LineId",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_products_MachineId",
                table: "products");

            migrationBuilder.DropColumn(
                name: "LineId",
                table: "products");

            migrationBuilder.DropColumn(
                name: "MachineId",
                table: "products");

            migrationBuilder.AddForeignKey(
                name: "FK_product_parts_lines_LineId",
                table: "product_parts",
                column: "LineId",
                principalTable: "lines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_product_parts_machines_MachineId",
                table: "product_parts",
                column: "MachineId",
                principalTable: "machines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_lines_LineId",
                table: "product_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_machines_MachineId",
                table: "product_parts");

            migrationBuilder.AddColumn<int>(
                name: "LineId",
                table: "products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MachineId",
                table: "products",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_LineId",
                table: "products",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_products_MachineId",
                table: "products",
                column: "MachineId");

            migrationBuilder.AddForeignKey(
                name: "FK_product_parts_lines_LineId",
                table: "product_parts",
                column: "LineId",
                principalTable: "lines",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_product_parts_machines_MachineId",
                table: "product_parts",
                column: "MachineId",
                principalTable: "machines",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_products_lines_LineId",
                table: "products",
                column: "LineId",
                principalTable: "lines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_products_machines_MachineId",
                table: "products",
                column: "MachineId",
                principalTable: "machines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
