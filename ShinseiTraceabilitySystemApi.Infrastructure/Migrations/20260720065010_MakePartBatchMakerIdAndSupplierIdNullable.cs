using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MakePartBatchMakerIdAndSupplierIdNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_batches_makers_MakerId",
                table: "part_batches");

            migrationBuilder.DropForeignKey(
                name: "FK_part_batches_suppliers_SupplierId",
                table: "part_batches");

            migrationBuilder.AlterColumn<int>(
                name: "SupplierId",
                table: "part_batches",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "MakerId",
                table: "part_batches",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_part_batches_makers_MakerId",
                table: "part_batches",
                column: "MakerId",
                principalTable: "makers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_part_batches_suppliers_SupplierId",
                table: "part_batches",
                column: "SupplierId",
                principalTable: "suppliers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_batches_makers_MakerId",
                table: "part_batches");

            migrationBuilder.DropForeignKey(
                name: "FK_part_batches_suppliers_SupplierId",
                table: "part_batches");

            migrationBuilder.AlterColumn<int>(
                name: "SupplierId",
                table: "part_batches",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "MakerId",
                table: "part_batches",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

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
        }
    }
}
