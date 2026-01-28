using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ChangePartToPartBatchOnOrderItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_order_items_parts_PartId",
                table: "order_items");

            migrationBuilder.RenameColumn(
                name: "PartId",
                table: "order_items",
                newName: "PartBatchId");

            migrationBuilder.RenameIndex(
                name: "IX_order_items_PartId",
                table: "order_items",
                newName: "IX_order_items_PartBatchId");

            migrationBuilder.AddForeignKey(
                name: "FK_order_items_part_batches_PartBatchId",
                table: "order_items",
                column: "PartBatchId",
                principalTable: "part_batches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_order_items_part_batches_PartBatchId",
                table: "order_items");

            migrationBuilder.RenameColumn(
                name: "PartBatchId",
                table: "order_items",
                newName: "PartId");

            migrationBuilder.RenameIndex(
                name: "IX_order_items_PartBatchId",
                table: "order_items",
                newName: "IX_order_items_PartId");

            migrationBuilder.AddForeignKey(
                name: "FK_order_items_parts_PartId",
                table: "order_items",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
