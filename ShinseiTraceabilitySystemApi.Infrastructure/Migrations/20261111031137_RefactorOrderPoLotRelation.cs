using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RefactorOrderPoLotRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "order_po_lots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    OrderPOId = table.Column<int>(type: "int", nullable: false),
                    OrderLotId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_po_lots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_order_po_lots_order_lot_OrderLotId",
                        column: x => x.OrderLotId,
                        principalTable: "order_lot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_order_po_lots_order_po_OrderPOId",
                        column: x => x.OrderPOId,
                        principalTable: "order_po",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_order_po_lots_OrderLotId",
                table: "order_po_lots",
                column: "OrderLotId");

            migrationBuilder.CreateIndex(
                name: "IX_order_po_lots_OrderPOId_OrderLotId",
                table: "order_po_lots",
                columns: new[] { "OrderPOId", "OrderLotId" },
                unique: true);

            migrationBuilder.Sql(
                "INSERT INTO order_po_lots (OrderPOId, OrderLotId, CreatedAt, UpdatedAt) " +
                "SELECT DISTINCT OrderPOId, OrderLotId, UTC_TIMESTAMP(6), UTC_TIMESTAMP(6) FROM orders;");

            migrationBuilder.AddColumn<int>(
                name: "OrderPoLotId",
                table: "orders",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE orders AS o " +
                "INNER JOIN order_po_lots AS reference " +
                "ON reference.OrderPOId = o.OrderPOId AND reference.OrderLotId = o.OrderLotId " +
                "SET o.OrderPoLotId = reference.Id;");

            migrationBuilder.AlterColumn<int>(
                name: "OrderPoLotId",
                table: "orders",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_OrderPoLotId",
                table: "orders",
                column: "OrderPoLotId");

            migrationBuilder.AddForeignKey(
                name: "FK_orders_order_po_lots_OrderPoLotId",
                table: "orders",
                column: "OrderPoLotId",
                principalTable: "order_po_lots",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropForeignKey(
                name: "FK_orders_order_lot_OrderLotId",
                table: "orders");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_order_po_OrderPOId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_OrderLotId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_OrderPOId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "OrderLotId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "OrderPOId",
                table: "orders");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OrderPOId",
                table: "orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OrderLotId",
                table: "orders",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE orders AS o " +
                "INNER JOIN order_po_lots AS reference ON reference.Id = o.OrderPoLotId " +
                "SET o.OrderPOId = reference.OrderPOId, o.OrderLotId = reference.OrderLotId;");

            migrationBuilder.AlterColumn<int>(
                name: "OrderPOId",
                table: "orders",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "OrderLotId",
                table: "orders",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_OrderPOId",
                table: "orders",
                column: "OrderPOId");

            migrationBuilder.CreateIndex(
                name: "IX_orders_OrderLotId",
                table: "orders",
                column: "OrderLotId");

            migrationBuilder.AddForeignKey(
                name: "FK_orders_order_lot_OrderLotId",
                table: "orders",
                column: "OrderLotId",
                principalTable: "order_lot",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_order_po_OrderPOId",
                table: "orders",
                column: "OrderPOId",
                principalTable: "order_po",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropForeignKey(
                name: "FK_orders_order_po_lots_OrderPoLotId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_OrderPoLotId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "OrderPoLotId",
                table: "orders");

            migrationBuilder.DropTable(
                name: "order_po_lots");
        }
    }
}
