using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddManyToManyModelPart : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_parts_models_ModelId",
                table: "parts");

            migrationBuilder.DropIndex(
                name: "IX_parts_ModelId",
                table: "parts");

            migrationBuilder.DropColumn(
                name: "ModelId",
                table: "parts");

            migrationBuilder.CreateTable(
                name: "model_parts",
                columns: table => new
                {
                    ModelId = table.Column<int>(type: "int", nullable: false),
                    PartId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_model_parts", x => new { x.ModelId, x.PartId });
                    table.ForeignKey(
                        name: "FK_model_parts_models_ModelId",
                        column: x => x.ModelId,
                        principalTable: "models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_model_parts_parts_PartId",
                        column: x => x.PartId,
                        principalTable: "parts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_model_parts_PartId",
                table: "model_parts",
                column: "PartId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "model_parts");

            migrationBuilder.AddColumn<int>(
                name: "ModelId",
                table: "parts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_parts_ModelId",
                table: "parts",
                column: "ModelId");

            migrationBuilder.AddForeignKey(
                name: "FK_parts_models_ModelId",
                table: "parts",
                column: "ModelId",
                principalTable: "models",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
