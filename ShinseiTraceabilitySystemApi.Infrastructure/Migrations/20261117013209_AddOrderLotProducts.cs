using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderLotProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "order_lot_products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    OrderLotId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_lot_products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_order_lot_products_order_lot_OrderLotId",
                        column: x => x.OrderLotId,
                        principalTable: "order_lot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_order_lot_products_products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_order_lot_products_OrderLotId_ProductId",
                table: "order_lot_products",
                columns: new[] { "OrderLotId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_lot_products_ProductId",
                table: "order_lot_products",
                column: "ProductId");

            // A shared quantity can only be attributed automatically to a single-product lot.
            migrationBuilder.Sql("""
                INSERT INTO order_lot_products (OrderLotId, ProductId, Quantity, CreatedAt, UpdatedAt)
                SELECT pairs.OrderLotId, pairs.ProductId,
                    CASE WHEN counts.ProductCount = 1 THEN lot.LotQuantity ELSE NULL END,
                    lot.CreatedAt, lot.UpdatedAt
                FROM (
                    SELECT DISTINCT reference.OrderLotId, orders.ProductId
                    FROM orders
                    INNER JOIN order_po_lots AS reference ON reference.Id = orders.OrderPoLotId
                    WHERE orders.ProductId IS NOT NULL
                ) AS pairs
                INNER JOIN order_lot AS lot ON lot.Id = pairs.OrderLotId
                INNER JOIN (
                    SELECT reference.OrderLotId, COUNT(DISTINCT orders.ProductId) AS ProductCount
                    FROM orders
                    INNER JOIN order_po_lots AS reference ON reference.Id = orders.OrderPoLotId
                    WHERE orders.ProductId IS NOT NULL
                    GROUP BY reference.OrderLotId
                ) AS counts ON counts.OrderLotId = pairs.OrderLotId;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_lot_products");
        }
    }
}
