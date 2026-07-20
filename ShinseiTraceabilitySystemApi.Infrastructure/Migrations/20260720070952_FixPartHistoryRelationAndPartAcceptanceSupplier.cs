using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixPartHistoryRelationAndPartAcceptanceSupplier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_histories_part_batches_PartBatchId1",
                table: "part_histories");

            migrationBuilder.DropIndex(
                name: "IX_part_histories_PartBatchId1",
                table: "part_histories");

            migrationBuilder.DropColumn(
                name: "PartBatchId1",
                table: "part_histories");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PartBatchId1",
                table: "part_histories",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_part_histories_PartBatchId1",
                table: "part_histories",
                column: "PartBatchId1");

            migrationBuilder.AddForeignKey(
                name: "FK_part_histories_part_batches_PartBatchId1",
                table: "part_histories",
                column: "PartBatchId1",
                principalTable: "part_batches",
                principalColumn: "Id");
        }
    }
}
