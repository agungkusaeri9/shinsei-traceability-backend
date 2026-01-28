using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPartIdToPartBatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PartId",
                table: "part_batches",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_part_batches_PartId",
                table: "part_batches",
                column: "PartId");

            migrationBuilder.AddForeignKey(
                name: "FK_part_batches_parts_PartId",
                table: "part_batches",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_batches_parts_PartId",
                table: "part_batches");

            migrationBuilder.DropIndex(
                name: "IX_part_batches_PartId",
                table: "part_batches");

            migrationBuilder.DropColumn(
                name: "PartId",
                table: "part_batches");
        }
    }
}
