using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueIndexToSTKNumberAndPartBatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_stk_number_sequences_SequenceDate",
                table: "stk_number_sequences",
                column: "SequenceDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_part_batches_StkNumber",
                table: "part_batches",
                column: "StkNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_stk_number_sequences_SequenceDate",
                table: "stk_number_sequences");

            migrationBuilder.DropIndex(
                name: "IX_part_batches_StkNumber",
                table: "part_batches");
        }
    }
}
