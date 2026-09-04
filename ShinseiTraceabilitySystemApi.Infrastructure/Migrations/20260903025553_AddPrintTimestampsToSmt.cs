using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShinseiTraceabilitySystemApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPrintTimestampsToSmt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FinishedAt",
                table: "smt",
                newName: "PrintStart");

            migrationBuilder.AddColumn<DateTime>(
                name: "PrintEnd",
                table: "smt",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrintEnd",
                table: "smt");

            migrationBuilder.RenameColumn(
                name: "PrintStart",
                table: "smt",
                newName: "FinishedAt");
        }
    }
}
