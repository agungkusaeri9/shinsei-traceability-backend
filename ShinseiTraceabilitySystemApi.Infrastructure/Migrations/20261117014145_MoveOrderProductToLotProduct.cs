using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    public partial class MoveOrderProductToLotProduct : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TEMPORARY TABLE IF EXISTS lot_product_migration_validation;");
            migrationBuilder.Sql("""
                CREATE TEMPORARY TABLE lot_product_migration_validation (
                    LotAndProduct varchar(160) NOT NULL,
                    CONSTRAINT Set_explicit_product_quantities_and_links_before_retry UNIQUE (LotAndProduct)
                );
                """);

            const string insertUnresolved = """
                INSERT INTO lot_product_migration_validation (LotAndProduct)
                SELECT CONCAT(lot.LotNumber, ' / product ', reference.ProductId)
                FROM order_lot_products AS reference
                INNER JOIN order_lot AS lot ON lot.Id = reference.OrderLotId
                INNER JOIN (
                    SELECT OrderLotId, COUNT(*) AS ProductCount
                    FROM order_lot_products GROUP BY OrderLotId
                ) AS counts ON counts.OrderLotId = reference.OrderLotId
                WHERE reference.Quantity <= 0 OR (counts.ProductCount > 1 AND reference.Quantity IS NULL)
                UNION
                SELECT DISTINCT CONCAT(lot.LotNumber, ' / missing product ', orders.ProductId)
                FROM orders
                INNER JOIN order_po_lots AS po_lot ON po_lot.Id = orders.OrderPoLotId
                INNER JOIN order_lot AS lot ON lot.Id = po_lot.OrderLotId
                LEFT JOIN order_lot_products AS reference
                    ON reference.OrderLotId = po_lot.OrderLotId AND reference.ProductId = orders.ProductId
                WHERE orders.ProductId IS NOT NULL AND reference.Id IS NULL
                UNION
                SELECT CONCAT(lot.LotNumber, ' / unassigned legacy quantity')
                FROM order_lot AS lot
                WHERE lot.LotQuantity IS NOT NULL AND NOT EXISTS (
                    SELECT 1 FROM order_lot_products AS reference WHERE reference.OrderLotId = lot.Id
                );
                """;

            // Fail with the lot/product that needs attention before changing persistent columns.
            migrationBuilder.Sql(insertUnresolved);
            migrationBuilder.Sql(insertUnresolved);
            migrationBuilder.Sql("DROP TEMPORARY TABLE lot_product_migration_validation;");

            migrationBuilder.AddColumn<int>(
                name: "OrderLotProductId", table: "orders", type: "int", nullable: true);

            migrationBuilder.Sql("""
                UPDATE orders
                INNER JOIN order_po_lots AS po_lot ON po_lot.Id = orders.OrderPoLotId
                INNER JOIN order_lot_products AS reference
                    ON reference.OrderLotId = po_lot.OrderLotId AND reference.ProductId = orders.ProductId
                SET orders.OrderLotProductId = reference.Id;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_orders_OrderLotProductId", table: "orders", column: "OrderLotProductId");
            migrationBuilder.AddForeignKey(
                name: "FK_orders_order_lot_products_OrderLotProductId", table: "orders",
                column: "OrderLotProductId", principalTable: "order_lot_products", principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropForeignKey(name: "FK_orders_products_ProductId", table: "orders");
            migrationBuilder.DropIndex(name: "IX_orders_ProductId", table: "orders");
            migrationBuilder.DropColumn(name: "ProductId", table: "orders");
            migrationBuilder.DropColumn(name: "LotQuantity", table: "order_lot");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TEMPORARY TABLE IF EXISTS lot_product_rollback_validation;");
            migrationBuilder.Sql("""
                CREATE TEMPORARY TABLE lot_product_rollback_validation (
                    LotId int NOT NULL,
                    CONSTRAINT Cannot_rollback_different_product_quantities UNIQUE (LotId)
                );
                """);
            const string insertConflicts = """
                INSERT INTO lot_product_rollback_validation (LotId)
                SELECT OrderLotId FROM order_lot_products
                GROUP BY OrderLotId
                HAVING COUNT(DISTINCT Quantity) > 1
                    OR (COUNT(Quantity) > 0 AND COUNT(Quantity) < COUNT(*));
                """;
            migrationBuilder.Sql(insertConflicts);
            migrationBuilder.Sql(insertConflicts);
            migrationBuilder.Sql("DROP TEMPORARY TABLE lot_product_rollback_validation;");

            migrationBuilder.AddColumn<int>(name: "ProductId", table: "orders", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "LotQuantity", table: "order_lot", type: "int", nullable: true);
            migrationBuilder.Sql("""
                UPDATE orders
                INNER JOIN order_lot_products AS reference ON reference.Id = orders.OrderLotProductId
                SET orders.ProductId = reference.ProductId;
                """);
            migrationBuilder.Sql("""
                UPDATE order_lot AS lot
                INNER JOIN (
                    SELECT OrderLotId, MAX(Quantity) AS Quantity
                    FROM order_lot_products GROUP BY OrderLotId
                ) AS quantities ON quantities.OrderLotId = lot.Id
                SET lot.LotQuantity = quantities.Quantity;
                """);
            migrationBuilder.CreateIndex(name: "IX_orders_ProductId", table: "orders", column: "ProductId");
            migrationBuilder.AddForeignKey(
                name: "FK_orders_products_ProductId", table: "orders", column: "ProductId",
                principalTable: "products", principalColumn: "Id", onDelete: ReferentialAction.SetNull);

            migrationBuilder.DropForeignKey(
                name: "FK_orders_order_lot_products_OrderLotProductId", table: "orders");
            migrationBuilder.DropIndex(name: "IX_orders_OrderLotProductId", table: "orders");
            migrationBuilder.DropColumn(name: "OrderLotProductId", table: "orders");
        }
    }
}
