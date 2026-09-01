using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIsActiveReasonToOrderItem_AddUpdatedByToOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "order_items",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "order_items",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_orders_UpdatedBy",
                table: "orders",
                column: "UpdatedBy");

            migrationBuilder.AddForeignKey(
                name: "FK_orders_users_UpdatedBy",
                table: "orders",
                column: "UpdatedBy",
                principalTable: "users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_orders_users_UpdatedBy",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_UpdatedBy",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "order_items");
        }
    }
}
