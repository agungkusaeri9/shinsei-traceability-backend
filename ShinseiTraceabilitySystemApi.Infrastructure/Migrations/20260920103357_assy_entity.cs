using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class assy_entity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assy",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    LotId = table.Column<int>(type: "int", nullable: false),
                    PartBatchId = table.Column<int>(type: "int", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assy", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assy_order_lot_LotId",
                        column: x => x.LotId,
                        principalTable: "order_lot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_assy_part_batches_PartBatchId",
                        column: x => x.PartBatchId,
                        principalTable: "part_batches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_assy_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_assy_LotId",
                table: "assy",
                column: "LotId");

            migrationBuilder.CreateIndex(
                name: "IX_assy_PartBatchId",
                table: "assy",
                column: "PartBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_assy_UserId",
                table: "assy",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assy");
        }
    }
}
