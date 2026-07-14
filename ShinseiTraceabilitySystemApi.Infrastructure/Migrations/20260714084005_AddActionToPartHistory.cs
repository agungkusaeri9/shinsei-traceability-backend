using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddActionToPartHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_smt_part_finish_orders_OrderId",
                table: "smt_part_finish");

            migrationBuilder.DropIndex(
                name: "IX_smt_part_finish_OrderId",
                table: "smt_part_finish");

            migrationBuilder.DropColumn(
                name: "OrderId",
                table: "smt_part_finish");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LotDate",
                table: "smt_part_finish",
                type: "datetime(6)",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AddColumn<int>(
                name: "Action",
                table: "part_histories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Remarks",
                table: "part_histories",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "order_and_smt_lots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    SmtPartFinishId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_and_smt_lots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_order_and_smt_lots_orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_order_and_smt_lots_smt_part_finish_SmtPartFinishId",
                        column: x => x.SmtPartFinishId,
                        principalTable: "smt_part_finish",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_order_and_smt_lots_OrderId",
                table: "order_and_smt_lots",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_order_and_smt_lots_SmtPartFinishId",
                table: "order_and_smt_lots",
                column: "SmtPartFinishId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_and_smt_lots");

            migrationBuilder.DropColumn(
                name: "Action",
                table: "part_histories");

            migrationBuilder.DropColumn(
                name: "Remarks",
                table: "part_histories");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "LotDate",
                table: "smt_part_finish",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)");

            migrationBuilder.AddColumn<int>(
                name: "OrderId",
                table: "smt_part_finish",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_smt_part_finish_OrderId",
                table: "smt_part_finish",
                column: "OrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_smt_part_finish_orders_OrderId",
                table: "smt_part_finish",
                column: "OrderId",
                principalTable: "orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
