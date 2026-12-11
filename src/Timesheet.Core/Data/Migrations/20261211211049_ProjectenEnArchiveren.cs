using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261211211049_ProjectenEnArchiveren : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "Gearchiveerd",
            table: "Klanten",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "Projecten",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                KlantId = table.Column<int>(type: "INTEGER", nullable: false),
                Naam = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false, collation: "NOCASE"),
                Gearchiveerd = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Projecten", x => x.Id);
                table.ForeignKey(
                    name: "FK_Projecten_Klanten_KlantId",
                    column: x => x.KlantId,
                    principalTable: "Klanten",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Projecten_KlantId_Naam",
            table: "Projecten",
            columns: new[] { "KlantId", "Naam" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Projecten");

        migrationBuilder.DropColumn(
            name: "Gearchiveerd",
            table: "Klanten");
    }
}
