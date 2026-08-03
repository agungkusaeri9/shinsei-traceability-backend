using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class product_part_machine_and_line_migration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LineId",
                table: "product_parts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MachineId",
                table: "product_parts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_parts_LineId",
                table: "product_parts",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_product_parts_MachineId",
                table: "product_parts",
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

            migrationBuilder.DropIndex(
                name: "IX_product_parts_LineId",
                table: "product_parts");

            migrationBuilder.DropIndex(
                name: "IX_product_parts_MachineId",
                table: "product_parts");

            migrationBuilder.DropColumn(
                name: "LineId",
                table: "product_parts");

            migrationBuilder.DropColumn(
                name: "MachineId",
                table: "product_parts");
        }
    }
}
