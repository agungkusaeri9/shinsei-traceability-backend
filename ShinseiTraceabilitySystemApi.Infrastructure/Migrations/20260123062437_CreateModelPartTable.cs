using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CreateModelPartTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_model_parts_models_ModelId",
                table: "model_parts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_model_parts",
                table: "model_parts");

            migrationBuilder.DropColumn(
                name: "Balance",
                table: "parts");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "parts",
                type: "varchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql("ALTER TABLE model_parts ADD Id int NOT NULL AUTO_INCREMENT PRIMARY KEY;");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "model_parts",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "model_parts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "model_parts",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_model_parts_ModelId",
                table: "model_parts",
                column: "ModelId");

            migrationBuilder.AddForeignKey(
                name: "FK_model_parts_models_ModelId",
                table: "model_parts",
                column: "ModelId",
                principalTable: "models",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_model_parts_models_ModelId",
                table: "model_parts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_model_parts",
                table: "model_parts");

            migrationBuilder.DropIndex(
                name: "IX_model_parts_ModelId",
                table: "model_parts");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "parts");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "model_parts");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "model_parts");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "model_parts");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "model_parts");

            migrationBuilder.AddColumn<int>(
                name: "Balance",
                table: "parts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_model_parts",
                table: "model_parts",
                columns: new[] { "ModelId", "PartId" });

            migrationBuilder.AddForeignKey(
                name: "FK_model_parts_models_ModelId",
                table: "model_parts",
                column: "ModelId",
                principalTable: "models",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
