using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIdToSmt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                SET @col_exists = (
                    SELECT COUNT(*)
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_NAME = 'smt'
                      AND COLUMN_NAME = 'UserId'
                );
                SET @sql = IF(@col_exists = 0,
                    'ALTER TABLE `smt` ADD `UserId` int NULL;',
                    'SELECT 1;'
                );
                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
            ");

            migrationBuilder.Sql(
                "UPDATE smt SET UserId = (SELECT Id FROM users ORDER BY Id LIMIT 1) WHERE UserId IS NULL;");

            migrationBuilder.AlterColumn<int>(
                name: "UserId",
                table: "smt",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.Sql(@"
                SET @idx_exists = (
                    SELECT COUNT(*)
                    FROM INFORMATION_SCHEMA.STATISTICS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_NAME = 'smt'
                      AND INDEX_NAME = 'IX_smt_UserId'
                );
                SET @sql = IF(@idx_exists = 0,
                    'CREATE INDEX `IX_smt_UserId` ON `smt` (`UserId`);',
                    'SELECT 1;'
                );
                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
            ");

            migrationBuilder.Sql(@"
                SET @fk_exists = (
                    SELECT COUNT(*)
                    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
                    WHERE CONSTRAINT_SCHEMA = DATABASE()
                      AND TABLE_NAME = 'smt'
                      AND CONSTRAINT_NAME = 'FK_smt_users_UserId'
                );
                SET @sql = IF(@fk_exists = 0,
                    'ALTER TABLE `smt` ADD CONSTRAINT `FK_smt_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `users` (`Id`) ON DELETE RESTRICT;',
                    'SELECT 1;'
                );
                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_smt_users_UserId",
                table: "smt");

            migrationBuilder.DropIndex(
                name: "IX_smt_UserId",
                table: "smt");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "smt");
        }
    }
}
