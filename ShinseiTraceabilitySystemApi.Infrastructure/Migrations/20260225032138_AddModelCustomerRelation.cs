using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddModelCustomerRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "models",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_models_CustomerId",
                table: "models",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_models_customers_CustomerId",
                table: "models",
                column: "CustomerId",
                principalTable: "customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_models_customers_CustomerId",
                table: "models");

            migrationBuilder.DropIndex(
                name: "IX_models_CustomerId",
                table: "models");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "models");
        }
    }
}
