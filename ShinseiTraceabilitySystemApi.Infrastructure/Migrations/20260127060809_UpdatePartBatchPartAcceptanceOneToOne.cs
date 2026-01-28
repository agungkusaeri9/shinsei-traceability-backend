using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePartBatchPartAcceptanceOneToOne : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // migrationBuilder.DropForeignKey(
            //     name: "FK_part_acceptances_part_batches_PartBatchId",
            //     table: "part_acceptances");

            migrationBuilder.Sql("DELETE FROM part_acceptances");
            migrationBuilder.Sql("DELETE FROM part_batches");

            migrationBuilder.DropIndex(
                name: "IX_part_acceptances_PartBatchId",
                table: "part_acceptances");

            // migrationBuilder.AddColumn<int>(
            //     name: "MakerId",
            //     table: "part_batches",
            //     type: "int",
            //     nullable: false,
            //     defaultValue: 0);

            // migrationBuilder.AddColumn<int>(
            //     name: "SupplierId",
            //     table: "part_batches",
            //     type: "int",
            //     nullable: false,
            //     defaultValue: 0);

            // migrationBuilder.CreateIndex(
            //     name: "IX_part_batches_MakerId",
            //     table: "part_batches",
            //     column: "MakerId");

            // migrationBuilder.CreateIndex(
            //     name: "IX_part_batches_SupplierId",
            //     table: "part_batches",
            //     column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_part_acceptances_PartBatchId",
                table: "part_acceptances",
                column: "PartBatchId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_part_batches_makers_MakerId",
                table: "part_batches",
                column: "MakerId",
                principalTable: "makers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_part_batches_suppliers_SupplierId",
                table: "part_batches",
                column: "SupplierId",
                principalTable: "suppliers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_part_acceptances_part_batches_PartBatchId",
                table: "part_acceptances",
                column: "PartBatchId",
                principalTable: "part_batches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_acceptances_part_batches_PartBatchId",
                table: "part_acceptances");

            migrationBuilder.DropForeignKey(
                name: "FK_part_batches_makers_MakerId",
                table: "part_batches");

            migrationBuilder.DropForeignKey(
                name: "FK_part_batches_suppliers_SupplierId",
                table: "part_batches");

            migrationBuilder.DropIndex(
                name: "IX_part_batches_MakerId",
                table: "part_batches");

            migrationBuilder.DropIndex(
                name: "IX_part_batches_SupplierId",
                table: "part_batches");

            migrationBuilder.DropIndex(
                name: "IX_part_acceptances_PartBatchId",
                table: "part_acceptances");

            migrationBuilder.DropColumn(
                name: "MakerId",
                table: "part_batches");

            migrationBuilder.DropColumn(
                name: "SupplierId",
                table: "part_batches");

            migrationBuilder.CreateIndex(
                name: "IX_part_acceptances_PartBatchId",
                table: "part_acceptances",
                column: "PartBatchId");

            migrationBuilder.AddForeignKey(
                name: "FK_part_acceptances_part_batches_PartBatchId",
                table: "part_acceptances",
                column: "PartBatchId",
                principalTable: "part_batches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
