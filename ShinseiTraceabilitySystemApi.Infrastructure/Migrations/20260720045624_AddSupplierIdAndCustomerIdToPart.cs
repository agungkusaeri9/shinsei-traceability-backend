using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplierIdAndCustomerIdToPart : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "parts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Desc",
                table: "parts",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "SupplierId",
                table: "parts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_parts_CustomerId",
                table: "parts",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_parts_SupplierId",
                table: "parts",
                column: "SupplierId");

            migrationBuilder.AddForeignKey(
                name: "FK_parts_customers_CustomerId",
                table: "parts",
                column: "CustomerId",
                principalTable: "customers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_parts_suppliers_SupplierId",
                table: "parts",
                column: "SupplierId",
                principalTable: "suppliers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_parts_customers_CustomerId",
                table: "parts");

            migrationBuilder.DropForeignKey(
                name: "FK_parts_suppliers_SupplierId",
                table: "parts");

            migrationBuilder.DropIndex(
                name: "IX_parts_CustomerId",
                table: "parts");

            migrationBuilder.DropIndex(
                name: "IX_parts_SupplierId",
                table: "parts");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "parts");

            migrationBuilder.DropColumn(
                name: "Desc",
                table: "parts");

            migrationBuilder.DropColumn(
                name: "SupplierId",
                table: "parts");
        }
    }
}
