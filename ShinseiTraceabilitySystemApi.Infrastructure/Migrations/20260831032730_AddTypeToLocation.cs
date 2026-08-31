using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTypeToLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "locations",
                type: "varchar(50)",
                maxLength: 50,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(@"
                UPDATE `locations` 
                SET `Type` = 'PCB' 
                WHERE `Level` = 'RACK' 
                  AND (
                    `Name` IN ('RAK A', 'RAK B', 'RAK C', 'RAK K', 'RAK L')
                    OR `Name` IN ('A', 'B', 'C', 'K', 'L')
                    OR `Name` LIKE 'RAK A%'
                    OR `Name` LIKE 'RAK B%'
                    OR `Name` LIKE 'RAK C%'
                    OR `Name` LIKE 'RAK K%'
                    OR `Name` LIKE 'RAK L%'
                  );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Type",
                table: "locations");
        }
    }
}
