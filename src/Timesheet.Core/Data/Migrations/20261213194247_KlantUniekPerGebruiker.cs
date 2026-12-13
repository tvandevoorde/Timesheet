using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261213194247_KlantUniekPerGebruiker : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Klanten_Code",
            table: "Klanten");

        migrationBuilder.DropIndex(
            name: "IX_Klanten_GebruikerId",
            table: "Klanten");

        migrationBuilder.DropIndex(
            name: "IX_Klanten_Naam",
            table: "Klanten");

        migrationBuilder.CreateIndex(
            name: "IX_Klanten_GebruikerId_Code",
            table: "Klanten",
            columns: new[] { "GebruikerId", "Code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Klanten_GebruikerId_Naam",
            table: "Klanten",
            columns: new[] { "GebruikerId", "Naam" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Klanten_GebruikerId_Code",
            table: "Klanten");

        migrationBuilder.DropIndex(
            name: "IX_Klanten_GebruikerId_Naam",
            table: "Klanten");

        migrationBuilder.CreateIndex(
            name: "IX_Klanten_Code",
            table: "Klanten",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Klanten_GebruikerId",
            table: "Klanten",
            column: "GebruikerId");

        migrationBuilder.CreateIndex(
            name: "IX_Klanten_Naam",
            table: "Klanten",
            column: "Naam",
            unique: true);
    }
}
