using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeparateOrderLotFromOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create the order_lot table first
            migrationBuilder.CreateTable(
                name: "order_lot",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    LotNumber = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_lot", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            // 2. Backfill order_lot from existing orders.LotNumber
            migrationBuilder.Sql(
                "INSERT INTO order_lot (LotNumber, CreatedAt, UpdatedAt) " +
                "SELECT DISTINCT LotNumber, NOW(6), NOW(6) FROM orders " +
                "WHERE LotNumber IS NOT NULL AND LotNumber <> ''");

            // Handle any empty/null LotNumbers with a sentinel row
            migrationBuilder.Sql(
                "INSERT INTO order_lot (LotNumber, CreatedAt, UpdatedAt) " +
                "SELECT '', NOW(6), NOW(6) FROM DUAL " +
                "WHERE NOT EXISTS (SELECT 1 FROM order_lot WHERE LotNumber = '')");

            // 3. Add OrderLotId as nullable first
            migrationBuilder.AddColumn<int>(
                name: "OrderLotId",
                table: "orders",
                type: "int",
                nullable: true);

            // 4. Backfill OrderLotId from the lot number match
            migrationBuilder.Sql(
                "UPDATE orders o " +
                "JOIN order_lot ol ON ol.LotNumber = o.LotNumber " +
                "SET o.OrderLotId = ol.Id");

            // 5. Set any remaining NULLs to the sentinel row (safety net)
            migrationBuilder.Sql(
                "UPDATE orders o " +
                "JOIN order_lot ol ON ol.LotNumber = '' " +
                "SET o.OrderLotId = ol.Id " +
                "WHERE o.OrderLotId IS NULL");

            // 6. Alter OrderLotId to non-nullable
            migrationBuilder.AlterColumn<int>(
                name: "OrderLotId",
                table: "orders",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 7. Add indexes and FK
            migrationBuilder.CreateIndex(
                name: "IX_orders_OrderLotId",
                table: "orders",
                column: "OrderLotId");

            migrationBuilder.CreateIndex(
                name: "IX_order_lot_LotNumber",
                table: "order_lot",
                column: "LotNumber",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_order_lot_OrderLotId",
                table: "orders",
                column: "OrderLotId",
                principalTable: "order_lot",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 8. Finally drop the old column
            migrationBuilder.DropColumn(
                name: "LotNumber",
                table: "orders");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. Re-add LotNumber column
            migrationBuilder.AddColumn<string>(
                name: "LotNumber",
                table: "orders",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            // 2. Backfill LotNumber from order_lot
            migrationBuilder.Sql(
                "UPDATE orders o " +
                "JOIN order_lot ol ON ol.Id = o.OrderLotId " +
                "SET o.LotNumber = ol.LotNumber");

            // 3. Drop FK, index, and OrderLotId
            migrationBuilder.DropForeignKey(
                name: "FK_orders_order_lot_OrderLotId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_OrderLotId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "OrderLotId",
                table: "orders");

            // 4. Drop order_lot table
            migrationBuilder.DropTable(
                name: "order_lot");
        }
    }
}
