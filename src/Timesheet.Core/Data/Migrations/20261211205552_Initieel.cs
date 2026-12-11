using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261211205552_Initieel : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Klanten",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Naam = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false, collation: "NOCASE"),
                Code = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false, collation: "NOCASE"),
                Kleur = table.Column<string>(type: "TEXT", maxLength: 7, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Klanten", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Klanten_Code",
            table: "Klanten",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Klanten_Naam",
            table: "Klanten",
            column: "Naam",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Klanten");
    }
}
