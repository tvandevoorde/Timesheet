using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261212111220_WeekregelingWerkdagen : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Werkdagen",
            table: "Weekregelingen",
            type: "INTEGER",
            nullable: false,
            defaultValue: 31); // bestaande regelingen: maandag tot vrijdag (Werkdagen.MaandagTotVrijdag)
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Werkdagen",
            table: "Weekregelingen");
    }
}
