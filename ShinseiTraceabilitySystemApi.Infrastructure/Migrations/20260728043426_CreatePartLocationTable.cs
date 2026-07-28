using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CreatePartLocationTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_parts_locations_LocationId",
                table: "parts");

            migrationBuilder.DropIndex(
                name: "IX_parts_LocationId",
                table: "parts");

            migrationBuilder.CreateTable(
                name: "part_locations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    PartId = table.Column<int>(type: "int", nullable: false),
                    LocationId = table.Column<int>(type: "int", nullable: false),
                    Qty = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_part_locations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_part_locations_locations_LocationId",
                        column: x => x.LocationId,
                        principalTable: "locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_part_locations_parts_PartId",
                        column: x => x.PartId,
                        principalTable: "parts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_part_locations_LocationId",
                table: "part_locations",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_part_locations_PartId_LocationId",
                table: "part_locations",
                columns: new[] { "PartId", "LocationId" },
                unique: true);

            migrationBuilder.Sql(
                sql: @"
INSERT IGNORE INTO part_locations (PartId, LocationId, Qty, CreatedAt, UpdatedAt)
SELECT  p.Id      AS PartId,
        p.LocationId AS LocationId,
        p.Qty     AS Qty,
        COALESCE(p.CreatedAt, NOW()) AS CreatedAt,
        COALESCE(p.UpdatedAt, NOW()) AS UpdatedAt
FROM    parts p
WHERE   p.LocationId IS NOT NULL
  AND   p.LocationId <> 0;
                ");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "parts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "parts",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                sql: @"
UPDATE parts p
INNER JOIN (
    SELECT pl.PartId, MIN(pl.LocationId) AS LocationId
    FROM part_locations pl
    GROUP BY pl.PartId
) src ON src.PartId = p.Id
SET p.LocationId = src.LocationId
WHERE p.LocationId IS NULL;
                ");

            migrationBuilder.DropTable(
                name: "part_locations");

            migrationBuilder.CreateIndex(
                name: "IX_parts_LocationId",
                table: "parts",
                column: "LocationId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_parts_locations_LocationId",
                table: "parts",
                column: "LocationId",
                principalTable: "locations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
