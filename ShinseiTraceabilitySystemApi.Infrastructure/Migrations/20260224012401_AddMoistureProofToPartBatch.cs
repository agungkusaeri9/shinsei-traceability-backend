using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMoistureProofToPartBatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_smt_part_registers_part_batches_StkNumber",
                table: "smt_part_registers");

            migrationBuilder.DropIndex(
                name: "IX_smt_part_registers_StkNumber",
                table: "smt_part_registers");

            migrationBuilder.DropColumn(
                name: "StkNumber",
                table: "smt_part_registers");

            migrationBuilder.DropColumn(
                name: "StkNumber",
                table: "part_histories");

            migrationBuilder.AddColumn<bool>(
                name: "MoistureProof",
                table: "part_batches",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_registers_PartBatchId",
                table: "smt_part_registers",
                column: "PartBatchId");

            migrationBuilder.AddForeignKey(
                name: "FK_smt_part_registers_part_batches_PartBatchId",
                table: "smt_part_registers",
                column: "PartBatchId",
                principalTable: "part_batches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_smt_part_registers_part_batches_PartBatchId",
                table: "smt_part_registers");

            migrationBuilder.DropIndex(
                name: "IX_smt_part_registers_PartBatchId",
                table: "smt_part_registers");

            migrationBuilder.DropColumn(
                name: "MoistureProof",
                table: "part_batches");

            migrationBuilder.AddColumn<int>(
                name: "StkNumber",
                table: "smt_part_registers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StkNumber",
                table: "part_histories",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_registers_StkNumber",
                table: "smt_part_registers",
                column: "StkNumber");

            migrationBuilder.AddForeignKey(
                name: "FK_smt_part_registers_part_batches_StkNumber",
                table: "smt_part_registers",
                column: "StkNumber",
                principalTable: "part_batches",
                principalColumn: "Id");
        }
    }
}
