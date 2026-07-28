using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPositionToPartLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_locations_parts_PartId",
                table: "part_locations");

            migrationBuilder.DropIndex(
                name: "IX_part_locations_PartId_LocationId",
                table: "part_locations");

            migrationBuilder.AddColumn<string>(
                name: "Position",
                table: "part_locations",
                type: "varchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(
                sql: @"
UPDATE part_locations pl
INNER JOIN locations l ON l.Id = pl.LocationId
SET    pl.Position = CASE
                        WHEN l.Level = 'FRONT' THEN 'FRONT'
                        WHEN l.Level = 'BACK'  THEN 'BACK'
                        ELSE ''
                     END
WHERE  pl.Position = '';
                ");

            migrationBuilder.Sql(
                sql: @"
UPDATE part_locations pl
INNER JOIN locations slot ON slot.Id = pl.LocationId
INNER JOIN locations bin  ON bin.Id  = slot.ParentLocationId
SET    pl.LocationId = bin.Id
WHERE  slot.Level IN ('FRONT','BACK');
                ");

            migrationBuilder.Sql(
                sql: @"
DELETE bad.*
FROM   part_locations bad
INNER JOIN (
    SELECT PartId, LocationId, Position, MIN(Id) AS keepId
    FROM   part_locations
    GROUP BY PartId, LocationId, Position
    HAVING COUNT(*) > 1
) keep_rows ON bad.PartId   = keep_rows.PartId
           AND bad.LocationId = keep_rows.LocationId
           AND bad.Position   = keep_rows.Position
           AND bad.Id        <> keep_rows.keepId;
                ");

            migrationBuilder.CreateIndex(
                name: "IX_part_locations_PartId_LocationId_Position",
                table: "part_locations",
                columns: new[] { "PartId", "LocationId", "Position" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_part_locations_parts_PartId",
                table: "part_locations",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_part_locations_parts_PartId",
                table: "part_locations");

            migrationBuilder.DropIndex(
                name: "IX_part_locations_PartId_LocationId_Position",
                table: "part_locations");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "part_locations");

            migrationBuilder.CreateIndex(
                name: "IX_part_locations_PartId_LocationId",
                table: "part_locations",
                columns: new[] { "PartId", "LocationId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_part_locations_parts_PartId",
                table: "part_locations",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
