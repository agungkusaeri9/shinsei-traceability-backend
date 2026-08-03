using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class order_machin_and_line_relation_migration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_orders_lines_LineId",
                table: "orders");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_machines_MachineId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_LineId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_MachineId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "LineId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "MachineId",
                table: "orders");

            migrationBuilder.AddColumn<int>(
                name: "LineId",
                table: "order_items",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MachineId",
                table: "order_items",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_items_LineId",
                table: "order_items",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_order_items_MachineId",
                table: "order_items",
                column: "MachineId");

            migrationBuilder.AddForeignKey(
                name: "FK_order_items_lines_LineId",
                table: "order_items",
                column: "LineId",
                principalTable: "lines",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_order_items_machines_MachineId",
                table: "order_items",
                column: "MachineId",
                principalTable: "machines",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_order_items_lines_LineId",
                table: "order_items");

            migrationBuilder.DropForeignKey(
                name: "FK_order_items_machines_MachineId",
                table: "order_items");

            migrationBuilder.DropIndex(
                name: "IX_order_items_LineId",
                table: "order_items");

            migrationBuilder.DropIndex(
                name: "IX_order_items_MachineId",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "LineId",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "MachineId",
                table: "order_items");

            migrationBuilder.AddColumn<int>(
                name: "LineId",
                table: "orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MachineId",
                table: "orders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_LineId",
                table: "orders",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_orders_MachineId",
                table: "orders",
                column: "MachineId");

            migrationBuilder.AddForeignKey(
                name: "FK_orders_lines_LineId",
                table: "orders",
                column: "LineId",
                principalTable: "lines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_machines_MachineId",
                table: "orders",
                column: "MachineId",
                principalTable: "machines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
