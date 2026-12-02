using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NutriLife.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFoodImportMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ImportadoEmUtc",
                table: "Alimentos",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Alimentos",
                keyColumn: "Id",
                keyValue: 1,
                column: "ImportadoEmUtc",
                value: null);

            migrationBuilder.UpdateData(
                table: "Alimentos",
                keyColumn: "Id",
                keyValue: 2,
                column: "ImportadoEmUtc",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImportadoEmUtc",
                table: "Alimentos");
        }
    }
}
