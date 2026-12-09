using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MoveLotQuantityToOrderLot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TEMPORARY TABLE IF EXISTS lot_quantity_conflicts;");
            migrationBuilder.Sql(
                "CREATE TEMPORARY TABLE lot_quantity_conflicts (" +
                "LotNumber varchar(50) NOT NULL, " +
                "CONSTRAINT Resolve_conflicting_lot_quantities_before_retry UNIQUE (LotNumber));");

            const string insertConflicts =
                "INSERT INTO lot_quantity_conflicts (LotNumber) " +
                "SELECT lot.LotNumber FROM orders AS o " +
                "INNER JOIN order_po_lots AS r ON r.Id = o.OrderPoLotId " +
                "INNER JOIN order_lot AS lot ON lot.Id = r.OrderLotId " +
                "GROUP BY lot.Id, lot.LotNumber HAVING COUNT(DISTINCT o.LotQuantity) > 1;";

            // A duplicate-key error identifies the conflicting lot before any persistent DDL.
            migrationBuilder.Sql(insertConflicts);
            migrationBuilder.Sql(insertConflicts);
            migrationBuilder.Sql("DROP TEMPORARY TABLE lot_quantity_conflicts;");

            migrationBuilder.AddColumn<int>(
                name: "LotQuantity",
                table: "order_lot",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE order_lot AS lot " +
                "INNER JOIN (SELECT r.OrderLotId, MAX(o.LotQuantity) AS LotQuantity " +
                "FROM orders AS o INNER JOIN order_po_lots AS r ON r.Id = o.OrderPoLotId " +
                "GROUP BY r.OrderLotId) AS quantities ON quantities.OrderLotId = lot.Id " +
                "SET lot.LotQuantity = quantities.LotQuantity;");

            migrationBuilder.DropColumn(
                name: "LotQuantity",
                table: "orders");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LotQuantity",
                table: "orders",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE orders AS o " +
                "INNER JOIN order_po_lots AS r ON r.Id = o.OrderPoLotId " +
                "INNER JOIN order_lot AS lot ON lot.Id = r.OrderLotId " +
                "SET o.LotQuantity = lot.LotQuantity;");

            migrationBuilder.DropColumn(
                name: "LotQuantity",
                table: "order_lot");
        }
    }
}
