using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProjectHistoryNew : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StkNumber",
                table: "part_histories",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "smt_part_registers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    PartBatchId = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    LineId = table.Column<int>(type: "int", nullable: false),
                    MachineId = table.Column<int>(type: "int", nullable: false),
                    ModelId = table.Column<int>(type: "int", nullable: false),
                    PCBModelFace = table.Column<string>(type: "varchar(1)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    StkNumber = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smt_part_registers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_smt_part_registers_customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_smt_part_registers_lines_LineId",
                        column: x => x.LineId,
                        principalTable: "lines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_smt_part_registers_machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_smt_part_registers_models_ModelId",
                        column: x => x.ModelId,
                        principalTable: "models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_smt_part_registers_part_batches_StkNumber",
                        column: x => x.StkNumber,
                        principalTable: "part_batches",
                        principalColumn: "Id");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_registers_CustomerId",
                table: "smt_part_registers",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_registers_LineId",
                table: "smt_part_registers",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_registers_MachineId",
                table: "smt_part_registers",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_registers_ModelId",
                table: "smt_part_registers",
                column: "ModelId");

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_registers_StkNumber",
                table: "smt_part_registers",
                column: "StkNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "smt_part_registers");

            migrationBuilder.DropColumn(
                name: "StkNumber",
                table: "part_histories");
        }
    }
}
