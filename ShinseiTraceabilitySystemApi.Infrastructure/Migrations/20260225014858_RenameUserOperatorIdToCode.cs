using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameUserOperatorIdToCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OperatorId",
                table: "users",
                newName: "Code");

            migrationBuilder.RenameIndex(
                name: "IX_users_OperatorId",
                table: "users",
                newName: "IX_users_Code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Code",
                table: "users",
                newName: "OperatorId");

            migrationBuilder.RenameIndex(
                name: "IX_users_Code",
                table: "users",
                newName: "IX_users_OperatorId");
        }
    }
}
