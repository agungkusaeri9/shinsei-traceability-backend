using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SupportProductPartPositionsInSmt : Migration
    {
        // Resolve only positions supported by actual assignments or unambiguous legacy lot ownership.
        private const string CandidateSql = """
            SELECT DISTINCT s.Id AS SmtId, pp.Id AS ProductPartId
            FROM smt AS s
            INNER JOIN part_batches AS b ON b.Id = s.PartBatchId
            INNER JOIN order_po_lots AS pol ON pol.OrderLotId = s.LotId
            INNER JOIN orders AS o ON o.OrderPoLotId = pol.Id
            INNER JOIN order_lot_products AS olp ON olp.Id = o.OrderLotProductId
            INNER JOIN order_parts AS op ON op.OrderId = o.Id AND op.PartId = b.PartId
            INNER JOIN product_parts AS pp ON pp.ProductId = olp.ProductId AND pp.PartId = b.PartId
            WHERE pp.LineId > 0 AND pp.MachineId > 0 AND pp.JetNumber >= 0
              AND (op.LineId IS NULL OR op.LineId = pp.LineId)
              AND (op.MachineId IS NULL OR op.MachineId = pp.MachineId)
              AND (
                EXISTS (SELECT 1 FROM order_part_stks AS link WHERE link.OrderPartId = op.Id AND link.PartBatchId = b.Id)
                OR NOT EXISTS (
                    SELECT 1 FROM order_part_stks AS link
                    INNER JOIN order_parts AS assigned ON assigned.Id = link.OrderPartId AND assigned.PartId = b.PartId
                    INNER JOIN orders AS owner ON owner.Id = assigned.OrderId
                    INNER JOIN order_po_lots AS owner_lot ON owner_lot.Id = owner.OrderPoLotId
                    WHERE link.PartBatchId = b.Id AND owner_lot.OrderLotId = s.LotId
                )
              );
            """;

        private static void Guard(MigrationBuilder builder, string constraint, string unresolved)
        {
            builder.Sql("DROP TEMPORARY TABLE IF EXISTS product_part_position_guard;");
            builder.Sql($"CREATE TEMPORARY TABLE product_part_position_guard (Id int NOT NULL, CONSTRAINT {constraint} UNIQUE (Id));");
            var insert = "INSERT INTO product_part_position_guard (Id) " + unresolved + ";";
            builder.Sql(insert);
            builder.Sql(insert);
            builder.Sql("DROP TEMPORARY TABLE product_part_position_guard;");
        }

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            Guard(migrationBuilder, "Cannot_migrate_duplicate_product_part_positions", """
                SELECT MIN(Id) FROM product_parts
                GROUP BY ProductId, PartId, JetNumber, LineId, MachineId HAVING COUNT(*) > 1
                """);
            migrationBuilder.Sql("DROP TEMPORARY TABLE IF EXISTS smt_position_candidates;");
            migrationBuilder.Sql("CREATE TEMPORARY TABLE smt_position_candidates AS " + CandidateSql);
            Guard(migrationBuilder, "Cannot_migrate_active_smt_without_unique_position", """
                SELECT s.Id FROM smt AS s
                LEFT JOIN (
                    SELECT SmtId, COUNT(*) AS MatchCount FROM smt_position_candidates GROUP BY SmtId
                ) AS matches ON matches.SmtId = s.Id
                WHERE COALESCE(matches.MatchCount, 0) <> 1
                  AND NOT EXISTS (SELECT 1 FROM smt AS newer WHERE newer.PartBatchId = s.PartBatchId AND newer.Id > s.Id)
                  AND EXISTS (
                    SELECT 1 FROM part_histories AS h
                    WHERE h.PartBatchId = s.PartBatchId AND h.AreaId = 3 AND h.Action = 4
                      AND NOT EXISTS (SELECT 1 FROM part_histories AS newer WHERE newer.PartBatchId = h.PartBatchId AND newer.Id > h.Id)
                  )
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_lines_LineId",
                table: "product_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_machines_MachineId",
                table: "product_parts");

            // Install the replacement before removing the index supporting the Product foreign key.
            migrationBuilder.CreateIndex(
                name: "IX_product_parts_ProductId_PartId_JetNumber_LineId_MachineId",
                table: "product_parts",
                columns: new[] { "ProductId", "PartId", "JetNumber", "LineId", "MachineId" },
                unique: true);
            migrationBuilder.DropIndex(
                name: "IX_product_parts_ProductId",
                table: "product_parts");

            migrationBuilder.AddColumn<int>(
                name: "ProductPartId",
                table: "smt",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE smt AS s
                INNER JOIN (
                    SELECT SmtId, MIN(ProductPartId) AS ProductPartId
                    FROM smt_position_candidates GROUP BY SmtId HAVING COUNT(*) = 1
                ) AS matches ON matches.SmtId = s.Id
                SET s.ProductPartId = matches.ProductPartId;
                """);
            migrationBuilder.Sql("DROP TEMPORARY TABLE smt_position_candidates;");

            migrationBuilder.CreateIndex(
                name: "IX_smt_ProductPartId",
                table: "smt",
                column: "ProductPartId");

            migrationBuilder.AddForeignKey(
                name: "FK_product_parts_lines_LineId",
                table: "product_parts",
                column: "LineId",
                principalTable: "lines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_product_parts_machines_MachineId",
                table: "product_parts",
                column: "MachineId",
                principalTable: "machines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_smt_product_parts_ProductPartId",
                table: "smt",
                column: "ProductPartId",
                principalTable: "product_parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            Guard(migrationBuilder, "Cannot_restore_single_product_part_requirement", """
                SELECT MIN(Id) FROM product_parts GROUP BY ProductId, PartId HAVING COUNT(*) > 1
                """);
            migrationBuilder.Sql("DROP TEMPORARY TABLE IF EXISTS smt_position_candidates;");
            migrationBuilder.Sql("CREATE TEMPORARY TABLE smt_position_candidates AS " + CandidateSql);
            Guard(migrationBuilder, "Cannot_discard_explicit_smt_position", """
                SELECT s.Id FROM smt AS s
                LEFT JOIN (
                    SELECT SmtId, COUNT(*) AS MatchCount, MIN(ProductPartId) AS ProductPartId
                    FROM smt_position_candidates GROUP BY SmtId
                ) AS matches ON matches.SmtId = s.Id
                WHERE s.ProductPartId IS NOT NULL
                  AND (COALESCE(matches.MatchCount, 0) <> 1 OR matches.ProductPartId <> s.ProductPartId)
                """);
            migrationBuilder.Sql("DROP TEMPORARY TABLE smt_position_candidates;");
            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_lines_LineId",
                table: "product_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_machines_MachineId",
                table: "product_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_smt_product_parts_ProductPartId",
                table: "smt");

            migrationBuilder.DropIndex(
                name: "IX_smt_ProductPartId",
                table: "smt");

            migrationBuilder.CreateIndex(
                name: "IX_product_parts_ProductId",
                table: "product_parts",
                column: "ProductId");
            migrationBuilder.DropIndex(
                name: "IX_product_parts_ProductId_PartId_JetNumber_LineId_MachineId",
                table: "product_parts");

            migrationBuilder.DropColumn(
                name: "ProductPartId",
                table: "smt");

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
    }
}
