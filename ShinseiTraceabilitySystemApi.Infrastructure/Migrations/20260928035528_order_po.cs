using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class order_po : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create the order_po table first
            migrationBuilder.CreateTable(
                name: "order_po",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    PONumber = table.Column<string>(type: "varchar(255)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_po", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            // 2. Backfill order_po from existing orders.PONumber
            migrationBuilder.Sql(
                "INSERT INTO order_po (PONumber, CreatedAt, UpdatedAt) " +
                "SELECT DISTINCT PONumber, NOW(6), NOW(6) FROM orders " +
                "WHERE PONumber IS NOT NULL AND PONumber <> ''");

            // Handle any empty/null PONumbers with a sentinel row
            migrationBuilder.Sql(
                "INSERT INTO order_po (PONumber, CreatedAt, UpdatedAt) " +
                "SELECT '', NOW(6), NOW(6) FROM DUAL " +
                "WHERE NOT EXISTS (SELECT 1 FROM order_po WHERE PONumber = '')");

            // 3. Add OrderPOId as nullable first
            migrationBuilder.AddColumn<int>(
                name: "OrderPOId",
                table: "orders",
                type: "int",
                nullable: true);

            // 4. Backfill OrderPOId from matching order_po rows
            migrationBuilder.Sql(
                "UPDATE orders o " +
                "JOIN order_po op ON op.PONumber = o.PONumber " +
                "SET o.OrderPOId = op.Id");

            // 5. Set any remaining NULLs to the sentinel row (safety net)
            migrationBuilder.Sql(
                "UPDATE orders o " +
                "JOIN order_po op ON op.PONumber = '' " +
                "SET o.OrderPOId = op.Id " +
                "WHERE o.OrderPOId IS NULL");

            // 6. Alter OrderPOId to non-nullable
            migrationBuilder.AlterColumn<int>(
                name: "OrderPOId",
                table: "orders",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 7. Add indexes and FK
            migrationBuilder.CreateIndex(
                name: "IX_orders_OrderPOId",
                table: "orders",
                column: "OrderPOId");

            migrationBuilder.CreateIndex(
                name: "IX_order_po_PONumber",
                table: "order_po",
                column: "PONumber",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_order_po_OrderPOId",
                table: "orders",
                column: "OrderPOId",
                principalTable: "order_po",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 8. Finally drop the old column
            migrationBuilder.DropColumn(
                name: "PONumber",
                table: "orders");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. Re-add PONumber column
            migrationBuilder.AddColumn<string>(
                name: "PONumber",
                table: "orders",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            // 2. Backfill PONumber from order_po
            migrationBuilder.Sql(
                "UPDATE orders o " +
                "JOIN order_po op ON op.Id = o.OrderPOId " +
                "SET o.PONumber = op.PONumber");

            // 3. Drop FK, index, and OrderPOId
            migrationBuilder.DropForeignKey(
                name: "FK_orders_order_po_OrderPOId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_OrderPOId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "OrderPOId",
                table: "orders");

            // 4. Drop order_po table
            migrationBuilder.DropTable(
                name: "order_po");
        }
    }
}
