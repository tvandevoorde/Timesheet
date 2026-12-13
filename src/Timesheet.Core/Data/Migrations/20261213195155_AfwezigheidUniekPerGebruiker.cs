using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261213195155_AfwezigheidUniekPerGebruiker : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Afwezigheden_Datum_Deel",
            table: "Afwezigheden");

        migrationBuilder.DropIndex(
            name: "IX_Afwezigheden_GebruikerId",
            table: "Afwezigheden");

        migrationBuilder.CreateIndex(
            name: "IX_Afwezigheden_GebruikerId_Datum_Deel",
            table: "Afwezigheden",
            columns: new[] { "GebruikerId", "Datum", "Deel" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Afwezigheden_GebruikerId_Datum_Deel",
            table: "Afwezigheden");

        migrationBuilder.CreateIndex(
            name: "IX_Afwezigheden_Datum_Deel",
            table: "Afwezigheden",
            columns: new[] { "Datum", "Deel" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Afwezigheden_GebruikerId",
            table: "Afwezigheden",
            column: "GebruikerId");
    }
}
