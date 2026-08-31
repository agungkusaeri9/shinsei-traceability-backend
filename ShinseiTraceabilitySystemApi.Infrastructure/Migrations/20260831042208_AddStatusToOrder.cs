using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStatusToOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "orders",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "CREATED")
                .Annotation("MySql:CharSet", "utf8mb4");

            // Backfill existing orders based on workflow progress
            migrationBuilder.Sql("UPDATE `orders` SET `Status` = 'CREATED' WHERE `Status` = '' OR `Status` IS NULL;");
            migrationBuilder.Sql("UPDATE `orders` SET `Status` = 'MATERIAL_FEEDING' WHERE `Id` IN (SELECT DISTINCT `OrderId` FROM `material_feedings`);");
            migrationBuilder.Sql("UPDATE `orders` SET `Status` = 'SMT_COMPLETED' WHERE `Id` IN (SELECT DISTINCT `OrderId` FROM `order_and_smt_lots`);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "orders");
        }
    }
}
