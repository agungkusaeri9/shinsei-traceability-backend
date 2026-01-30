using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateMaterialFeedingRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_material_feedings_OrderId",
                table: "material_feedings",
                column: "OrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_material_feedings_orders_OrderId",
                table: "material_feedings",
                column: "OrderId",
                principalTable: "orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_material_feedings_orders_OrderId",
                table: "material_feedings");

            migrationBuilder.DropIndex(
                name: "IX_material_feedings_OrderId",
                table: "material_feedings");
        }
    }
}
