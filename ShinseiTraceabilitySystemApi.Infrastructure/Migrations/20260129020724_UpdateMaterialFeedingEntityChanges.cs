using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateMaterialFeedingEntityChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedDate",
                table: "material_feedings",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_material_feedings_PartBatchId",
                table: "material_feedings",
                column: "PartBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_material_feedings_WorkerId",
                table: "material_feedings",
                column: "WorkerId");

            migrationBuilder.AddForeignKey(
                name: "FK_material_feedings_part_batches_PartBatchId",
                table: "material_feedings",
                column: "PartBatchId",
                principalTable: "part_batches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_material_feedings_users_WorkerId",
                table: "material_feedings",
                column: "WorkerId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_material_feedings_part_batches_PartBatchId",
                table: "material_feedings");

            migrationBuilder.DropForeignKey(
                name: "FK_material_feedings_users_WorkerId",
                table: "material_feedings");

            migrationBuilder.DropIndex(
                name: "IX_material_feedings_PartBatchId",
                table: "material_feedings");

            migrationBuilder.DropIndex(
                name: "IX_material_feedings_WorkerId",
                table: "material_feedings");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedDate",
                table: "material_feedings",
                type: "datetime(6)",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)");
        }
    }
}
