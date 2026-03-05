using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SmtPartFinish : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "smt_part_finish",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    RunningNumber = table.Column<int>(type: "int", nullable: false),
                    LotDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smt_part_finish", x => x.Id);
                    table.ForeignKey(
                        name: "FK_smt_part_finish_orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_finish_LotDate_RunningNumber",
                table: "smt_part_finish",
                columns: new[] { "LotDate", "RunningNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_finish_OrderId",
                table: "smt_part_finish",
                column: "OrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "smt_part_finish");
        }
    }
}
