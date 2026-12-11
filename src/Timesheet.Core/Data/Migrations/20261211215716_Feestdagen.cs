using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261211215716_Feestdagen : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Feestdagen",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Datum = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Naam = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Feestdagen", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "FeestdagJaren",
            columns: table => new
            {
                Jaar = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FeestdagJaren", x => x.Jaar);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Feestdagen_Datum",
            table: "Feestdagen",
            column: "Datum",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Feestdagen");

        migrationBuilder.DropTable(
            name: "FeestdagJaren");
    }
}
