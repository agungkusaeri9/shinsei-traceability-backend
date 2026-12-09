using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    public partial class ReplaceSmtOrderWithLot : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "LotId", table: "smt", type: "int", nullable: true);
            migrationBuilder.Sql("""
                UPDATE smt
                INNER JOIN orders ON orders.Id = smt.OrderId
                INNER JOIN order_po_lots AS reference ON reference.Id = orders.OrderPoLotId
                SET smt.LotId = reference.OrderLotId;
                """);
            migrationBuilder.AlterColumn<int>(
                name: "LotId", table: "smt", type: "int", nullable: false,
                oldClrType: typeof(int), oldType: "int", oldNullable: true);
            migrationBuilder.CreateIndex(name: "IX_smt_LotId", table: "smt", column: "LotId");
            migrationBuilder.AddForeignKey(
                name: "FK_smt_order_lot_LotId", table: "smt", column: "LotId",
                principalTable: "order_lot", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropForeignKey(name: "FK_smt_orders_OrderId", table: "smt");
            migrationBuilder.DropIndex(name: "IX_smt_OrderId", table: "smt");
            migrationBuilder.DropColumn(name: "OrderId", table: "smt");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TEMPORARY TABLE IF EXISTS smt_order_rollback_validation;");
            migrationBuilder.Sql("""
                CREATE TEMPORARY TABLE smt_order_rollback_validation (
                    SmtId int NOT NULL,
                    CONSTRAINT Cannot_restore_missing_or_ambiguous_smt_order UNIQUE (SmtId)
                );
                """);
            const string insertUnresolved = """
                INSERT INTO smt_order_rollback_validation (SmtId)
                SELECT smt.Id
                FROM smt
                LEFT JOIN (
                    SELECT registered.Id AS SmtId, COUNT(DISTINCT orders.Id) AS OrderCount
                    FROM smt AS registered
                    INNER JOIN order_po_lots AS reference ON reference.OrderLotId = registered.LotId
                    INNER JOIN orders ON orders.OrderPoLotId = reference.Id
                    INNER JOIN order_parts AS part ON part.OrderId = orders.Id
                    INNER JOIN order_part_stks AS link
                        ON link.OrderPartId = part.Id AND link.PartBatchId = registered.PartBatchId
                    GROUP BY registered.Id
                ) AS matches ON matches.SmtId = smt.Id
                WHERE COALESCE(matches.OrderCount, 0) <> 1;
                """;

            // Lot ownership cannot be converted back by arbitrarily picking one matching order.
            migrationBuilder.Sql(insertUnresolved);
            migrationBuilder.Sql(insertUnresolved);
            migrationBuilder.Sql("DROP TEMPORARY TABLE smt_order_rollback_validation;");

            migrationBuilder.AddColumn<int>(name: "OrderId", table: "smt", type: "int", nullable: true);
            migrationBuilder.Sql("""
                UPDATE smt
                INNER JOIN order_po_lots AS reference ON reference.OrderLotId = smt.LotId
                INNER JOIN orders ON orders.OrderPoLotId = reference.Id
                INNER JOIN order_parts AS part ON part.OrderId = orders.Id
                INNER JOIN order_part_stks AS link
                    ON link.OrderPartId = part.Id AND link.PartBatchId = smt.PartBatchId
                SET smt.OrderId = orders.Id;
                """);
            migrationBuilder.AlterColumn<int>(
                name: "OrderId", table: "smt", type: "int", nullable: false,
                oldClrType: typeof(int), oldType: "int", oldNullable: true);
            migrationBuilder.CreateIndex(name: "IX_smt_OrderId", table: "smt", column: "OrderId");
            migrationBuilder.AddForeignKey(
                name: "FK_smt_orders_OrderId", table: "smt", column: "OrderId",
                principalTable: "orders", principalColumn: "Id", onDelete: ReferentialAction.Cascade);

            migrationBuilder.DropForeignKey(name: "FK_smt_order_lot_LotId", table: "smt");
            migrationBuilder.DropIndex(name: "IX_smt_LotId", table: "smt");
            migrationBuilder.DropColumn(name: "LotId", table: "smt");
        }
    }
}
