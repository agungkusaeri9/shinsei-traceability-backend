using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestrictPartDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_model_parts_parts_PartId",
                table: "model_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_order_items_parts_PartId",
                table: "order_items");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_models_ModelId",
                table: "orders");

            migrationBuilder.AddForeignKey(
                name: "FK_model_parts_parts_PartId",
                table: "model_parts",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_order_items_parts_PartId",
                table: "order_items",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_models_ModelId",
                table: "orders",
                column: "ModelId",
                principalTable: "models",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_model_parts_parts_PartId",
                table: "model_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_order_items_parts_PartId",
                table: "order_items");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_models_ModelId",
                table: "orders");

            migrationBuilder.AddForeignKey(
                name: "FK_model_parts_parts_PartId",
                table: "model_parts",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_order_items_parts_PartId",
                table: "order_items",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_models_ModelId",
                table: "orders",
                column: "ModelId",
                principalTable: "models",
                principalColumn: "Id");
        }
    }
}
