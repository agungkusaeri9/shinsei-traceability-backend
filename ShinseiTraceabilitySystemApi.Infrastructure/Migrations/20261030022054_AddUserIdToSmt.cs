using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIdToSmt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UserId",
                table: "smt",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE smt SET UserId = (SELECT Id FROM users ORDER BY Id LIMIT 1) WHERE UserId IS NULL;");

            migrationBuilder.AlterColumn<int>(
                name: "UserId",
                table: "smt",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_smt_UserId",
                table: "smt",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_smt_users_UserId",
                table: "smt",
                column: "UserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_smt_users_UserId",
                table: "smt");

            migrationBuilder.DropIndex(
                name: "IX_smt_UserId",
                table: "smt");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "smt");
        }
    }
}
