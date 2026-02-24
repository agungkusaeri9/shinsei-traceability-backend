using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MaterialFeedingItems_Update : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_material_feedings_part_batches_PartBatchId",
                table: "material_feedings");

            migrationBuilder.DropIndex(
                name: "IX_material_feedings_PartBatchId",
                table: "material_feedings");

            migrationBuilder.DropColumn(
                name: "PartBatchId",
                table: "material_feedings");

            migrationBuilder.CreateTable(
                name: "material_feeding_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    MaterialFeedingId = table.Column<int>(type: "int", nullable: false),
                    PartBatchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_material_feeding_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_material_feeding_items_material_feedings_MaterialFeedingId",
                        column: x => x.MaterialFeedingId,
                        principalTable: "material_feedings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_material_feeding_items_part_batches_PartBatchId",
                        column: x => x.PartBatchId,
                        principalTable: "part_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_material_feeding_items_MaterialFeedingId",
                table: "material_feeding_items",
                column: "MaterialFeedingId");

            migrationBuilder.CreateIndex(
                name: "IX_material_feeding_items_PartBatchId",
                table: "material_feeding_items",
                column: "PartBatchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "material_feeding_items");

            migrationBuilder.AddColumn<int>(
                name: "PartBatchId",
                table: "material_feedings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_material_feedings_PartBatchId",
                table: "material_feedings",
                column: "PartBatchId");

            migrationBuilder.AddForeignKey(
                name: "FK_material_feedings_part_batches_PartBatchId",
                table: "material_feedings",
                column: "PartBatchId",
                principalTable: "part_batches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
