using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePrinterConfigAreaToAreaId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Area",
                table: "printer_configs");

            migrationBuilder.AddColumn<int>(
                name: "AreaId",
                table: "printer_configs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_printer_configs_AreaId",
                table: "printer_configs",
                column: "AreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_printer_configs_areas_AreaId",
                table: "printer_configs",
                column: "AreaId",
                principalTable: "areas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_printer_configs_areas_AreaId",
                table: "printer_configs");

            migrationBuilder.DropIndex(
                name: "IX_printer_configs_AreaId",
                table: "printer_configs");

            migrationBuilder.DropColumn(
                name: "AreaId",
                table: "printer_configs");

            migrationBuilder.AddColumn<string>(
                name: "Area",
                table: "printer_configs",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");
        }
    }
}
