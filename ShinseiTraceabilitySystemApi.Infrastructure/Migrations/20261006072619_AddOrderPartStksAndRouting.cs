using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderPartStksAndRouting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LineId",
                table: "order_parts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MachineId",
                table: "order_parts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "order_part_stks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    OrderPartId = table.Column<int>(type: "int", nullable: false),
                    PartBatchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_part_stks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_order_part_stks_order_parts_OrderPartId",
                        column: x => x.OrderPartId,
                        principalTable: "order_parts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_order_part_stks_part_batches_PartBatchId",
                        column: x => x.PartBatchId,
                        principalTable: "part_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_order_parts_LineId",
                table: "order_parts",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_order_parts_MachineId",
                table: "order_parts",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_order_part_stks_OrderPartId_PartBatchId",
                table: "order_part_stks",
                columns: new[] { "OrderPartId", "PartBatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_part_stks_PartBatchId",
                table: "order_part_stks",
                column: "PartBatchId");

            migrationBuilder.AddForeignKey(
                name: "FK_order_parts_lines_LineId",
                table: "order_parts",
                column: "LineId",
                principalTable: "lines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_order_parts_machines_MachineId",
                table: "order_parts",
                column: "MachineId",
                principalTable: "machines",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_order_parts_lines_LineId",
                table: "order_parts");

            migrationBuilder.DropForeignKey(
                name: "FK_order_parts_machines_MachineId",
                table: "order_parts");

            migrationBuilder.DropTable(
                name: "order_part_stks");

            migrationBuilder.DropIndex(
                name: "IX_order_parts_LineId",
                table: "order_parts");

            migrationBuilder.DropIndex(
                name: "IX_order_parts_MachineId",
                table: "order_parts");

            migrationBuilder.DropColumn(
                name: "LineId",
                table: "order_parts");

            migrationBuilder.DropColumn(
                name: "MachineId",
                table: "order_parts");
        }
    }
}
