using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMaterialFeedingAllocationsAndSurplus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "allocated_quantity",
                table: "material_feeding_items",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "surplus",
                table: "material_feeding_items",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "allocated_quantity",
                table: "material_feeding_items");

            migrationBuilder.DropColumn(
                name: "surplus",
                table: "material_feeding_items");
        }
    }
}
