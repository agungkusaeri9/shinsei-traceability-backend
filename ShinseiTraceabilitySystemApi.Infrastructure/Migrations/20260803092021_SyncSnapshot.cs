using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                SET @fk1 = (SELECT CONSTRAINT_NAME FROM information_schema.TABLE_CONSTRAINTS WHERE CONSTRAINT_SCHEMA = DATABASE() AND TABLE_NAME = 'product_parts' AND CONSTRAINT_NAME = 'FK_product_parts_lines_LineId' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
                SET @sql1 = IF(@fk1 IS NOT NULL, 'ALTER TABLE `product_parts` DROP FOREIGN KEY `FK_product_parts_lines_LineId`', 'SELECT 1');
                PREPARE stmt1 FROM @sql1; EXECUTE stmt1; DEALLOCATE PREPARE stmt1;

                SET @fk2 = (SELECT CONSTRAINT_NAME FROM information_schema.TABLE_CONSTRAINTS WHERE CONSTRAINT_SCHEMA = DATABASE() AND TABLE_NAME = 'product_parts' AND CONSTRAINT_NAME = 'FK_product_parts_machines_MachineId' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
                SET @sql2 = IF(@fk2 IS NOT NULL, 'ALTER TABLE `product_parts` DROP FOREIGN KEY `FK_product_parts_machines_MachineId`', 'SELECT 1');
                PREPARE stmt2 FROM @sql2; EXECUTE stmt2; DEALLOCATE PREPARE stmt2;

                SET @fk3 = (SELECT CONSTRAINT_NAME FROM information_schema.TABLE_CONSTRAINTS WHERE CONSTRAINT_SCHEMA = DATABASE() AND TABLE_NAME = 'products' AND CONSTRAINT_NAME = 'FK_products_lines_LineId' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
                SET @sql3 = IF(@fk3 IS NOT NULL, 'ALTER TABLE `products` DROP FOREIGN KEY `FK_products_lines_LineId`', 'SELECT 1');
                PREPARE stmt3 FROM @sql3; EXECUTE stmt3; DEALLOCATE PREPARE stmt3;

                SET @fk4 = (SELECT CONSTRAINT_NAME FROM information_schema.TABLE_CONSTRAINTS WHERE CONSTRAINT_SCHEMA = DATABASE() AND TABLE_NAME = 'products' AND CONSTRAINT_NAME = 'FK_products_machines_MachineId' AND CONSTRAINT_TYPE = 'FOREIGN KEY');
                SET @sql4 = IF(@fk4 IS NOT NULL, 'ALTER TABLE `products` DROP FOREIGN KEY `FK_products_machines_MachineId`', 'SELECT 1');
                PREPARE stmt4 FROM @sql4; EXECUTE stmt4; DEALLOCATE PREPARE stmt4;

                SET @ix1 = (SELECT INDEX_NAME FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'products' AND INDEX_NAME = 'IX_products_LineId');
                SET @sql5 = IF(@ix1 IS NOT NULL, 'ALTER TABLE `products` DROP INDEX `IX_products_LineId`', 'SELECT 1');
                PREPARE stmt5 FROM @sql5; EXECUTE stmt5; DEALLOCATE PREPARE stmt5;

                SET @ix2 = (SELECT INDEX_NAME FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'products' AND INDEX_NAME = 'IX_products_MachineId');
                SET @sql6 = IF(@ix2 IS NOT NULL, 'ALTER TABLE `products` DROP INDEX `IX_products_MachineId`', 'SELECT 1');
                PREPARE stmt6 FROM @sql6; EXECUTE stmt6; DEALLOCATE PREPARE stmt6;

                SET @col1 = (SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'products' AND COLUMN_NAME = 'LineId');
                SET @sql7 = IF(@col1 IS NOT NULL, 'ALTER TABLE `products` DROP COLUMN `LineId`', 'SELECT 1');
                PREPARE stmt7 FROM @sql7; EXECUTE stmt7; DEALLOCATE PREPARE stmt7;

                SET @col2 = (SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'products' AND COLUMN_NAME = 'MachineId');
                SET @sql8 = IF(@col2 IS NOT NULL, 'ALTER TABLE `products` DROP COLUMN `MachineId`', 'SELECT 1');
                PREPARE stmt8 FROM @sql8; EXECUTE stmt8; DEALLOCATE PREPARE stmt8;
            ");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_lines_LineId",
                table: "product_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_product_parts_machines_MachineId",
                table: "product_parts");

            migrationBuilder.AddColumn<int>(
                name: "LineId",
                table: "products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MachineId",
                table: "products",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_LineId",
                table: "products",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_products_MachineId",
                table: "products",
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

            migrationBuilder.AddForeignKey(
                name: "FK_products_lines_LineId",
                table: "products",
                column: "LineId",
                principalTable: "lines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_products_machines_MachineId",
                table: "products",
                column: "MachineId",
                principalTable: "machines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
