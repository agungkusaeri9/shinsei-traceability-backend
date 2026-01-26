using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPCBModelToOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PCBModelId",
                table: "orders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_PCBModelId",
                table: "orders",
                column: "PCBModelId");

            migrationBuilder.AddForeignKey(
                name: "FK_orders_pcb_models_PCBModelId",
                table: "orders",
                column: "PCBModelId",
                principalTable: "pcb_models",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_orders_pcb_models_PCBModelId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_PCBModelId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "PCBModelId",
                table: "orders");
        }
    }
}
