using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261212085732_Afwezigheden : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Afwezigheden",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Datum = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Soort = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Deel = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                KlantId = table.Column<int>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Afwezigheden", x => x.Id);
                table.ForeignKey(
                    name: "FK_Afwezigheden_Klanten_KlantId",
                    column: x => x.KlantId,
                    principalTable: "Klanten",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Afwezigheden_Datum_Deel",
            table: "Afwezigheden",
            columns: new[] { "Datum", "Deel" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Afwezigheden_KlantId",
            table: "Afwezigheden",
            column: "KlantId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Afwezigheden");
    }
}
