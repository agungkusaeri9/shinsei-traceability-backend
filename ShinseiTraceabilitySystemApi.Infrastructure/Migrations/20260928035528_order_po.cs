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
            // 1. Drop leftover FK/index from a partially-applied migration attempt
            migrationBuilder.Sql(@"
                SET @fk_exists = (SELECT COUNT(*) FROM information_schema.table_constraints
                    WHERE constraint_schema = DATABASE() AND table_name = 'orders'
                    AND constraint_name = 'FK_orders_order_po_OrderPOId' AND constraint_type = 'FOREIGN KEY');
                SET @drop_fk = IF(@fk_exists > 0,
                    'ALTER TABLE orders DROP FOREIGN KEY FK_orders_order_po_OrderPOId',
                    'SELECT 1');
                PREPARE stmt FROM @drop_fk; EXECUTE stmt; DEALLOCATE PREPARE stmt;

                SET @idx_exists = (SELECT COUNT(*) FROM information_schema.statistics
                    WHERE table_schema = DATABASE() AND table_name = 'orders' AND index_name = 'IX_orders_OrderPOId');
                SET @drop_idx = IF(@idx_exists > 0,
                    'DROP INDEX IX_orders_OrderPOId ON orders',
                    'SELECT 1');
                PREPARE stmt FROM @drop_idx; EXECUTE stmt; DEALLOCATE PREPARE stmt;
            ");

            // 2. Drop OrderPOId column if it exists (added by broken migration with defaultValue: 0)
            migrationBuilder.Sql(@"
                SET @opo_exists = (SELECT COUNT(*) FROM information_schema.columns
                    WHERE table_schema = DATABASE() AND table_name = 'orders' AND column_name = 'OrderPOId');
                SET @drop_opo = IF(@opo_exists > 0,
                    'ALTER TABLE orders DROP COLUMN OrderPOId',
                    'SELECT 1');
                PREPARE stmt FROM @drop_opo; EXECUTE stmt; DEALLOCATE PREPARE stmt;
            ");

            // 3. Create the order_po table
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

            // 4. Backfill order_po from existing orders.PONumber (only if column still exists)
            migrationBuilder.Sql(@"
                SET @po_exists = (SELECT COUNT(*) FROM information_schema.columns
                    WHERE table_schema = DATABASE() AND table_name = 'orders' AND column_name = 'PONumber');
                SET @backfill = IF(@po_exists > 0,
                    'INSERT INTO order_po (PONumber, CreatedAt, UpdatedAt) SELECT DISTINCT PONumber, NOW(6), NOW(6) FROM orders WHERE PONumber IS NOT NULL AND PONumber != ''''',
                    'SELECT 1');
                PREPARE stmt FROM @backfill; EXECUTE stmt; DEALLOCATE PREPARE stmt;
            ");

            // 5. Add sentinel row for empty PONumber (safety net for orders without a PO)
            migrationBuilder.Sql(@"
                INSERT INTO order_po (PONumber, CreatedAt, UpdatedAt)
                SELECT '', NOW(6), NOW(6) FROM DUAL
                WHERE NOT EXISTS (SELECT 1 FROM order_po WHERE PONumber = '');
            ");

            // 6. Add OrderPOId column as nullable
            migrationBuilder.AddColumn<int>(
                name: "OrderPOId",
                table: "orders",
                type: "int",
                nullable: true);

            // 7. Backfill OrderPOId (from PONumber match if available, else sentinel)
            migrationBuilder.Sql(@"
                SET @po_exists = (SELECT COUNT(*) FROM information_schema.columns
                    WHERE table_schema = DATABASE() AND table_name = 'orders' AND column_name = 'PONumber');
                SET @backfill_opo = IF(@po_exists > 0,
                    'UPDATE orders o JOIN order_po op ON op.PONumber = o.PONumber SET o.OrderPOId = op.Id WHERE o.OrderPOId IS NULL',
                    'UPDATE orders o JOIN order_po op ON op.PONumber = '''' SET o.OrderPOId = op.Id WHERE o.OrderPOId IS NULL');
                PREPARE stmt FROM @backfill_opo; EXECUTE stmt; DEALLOCATE PREPARE stmt;
            ");

            // 8. Safety net: any remaining NULLs point to sentinel
            migrationBuilder.Sql(@"
                UPDATE orders o JOIN order_po op ON op.PONumber = '' SET o.OrderPOId = op.Id WHERE o.OrderPOId IS NULL;
            ");

            // 9. Alter OrderPOId to non-nullable
            migrationBuilder.AlterColumn<int>(
                name: "OrderPOId",
                table: "orders",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 10. Add indexes
            migrationBuilder.CreateIndex(
                name: "IX_orders_OrderPOId",
                table: "orders",
                column: "OrderPOId");

            migrationBuilder.CreateIndex(
                name: "IX_order_po_PONumber",
                table: "order_po",
                column: "PONumber",
                unique: true);

            // 11. Add FK
            migrationBuilder.AddForeignKey(
                name: "FK_orders_order_po_OrderPOId",
                table: "orders",
                column: "OrderPOId",
                principalTable: "order_po",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 12. Drop PONumber column if it still exists
            migrationBuilder.Sql(@"
                SET @po_exists = (SELECT COUNT(*) FROM information_schema.columns
                    WHERE table_schema = DATABASE() AND table_name = 'orders' AND column_name = 'PONumber');
                SET @drop_po = IF(@po_exists > 0,
                    'ALTER TABLE orders DROP COLUMN PONumber',
                    'SELECT 1');
                PREPARE stmt FROM @drop_po; EXECUTE stmt; DEALLOCATE PREPARE stmt;
            ");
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
            migrationBuilder.Sql(@"
                UPDATE orders o JOIN order_po op ON op.Id = o.OrderPOId SET o.PONumber = op.PONumber;
            ");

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
