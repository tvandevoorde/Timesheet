using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261211212546_Weekregelingen : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Weekregelingen",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                KlantId = table.Column<int>(type: "INTEGER", nullable: false),
                GeldigVanaf = table.Column<DateOnly>(type: "TEXT", nullable: false),
                WeekMinuten = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Weekregelingen", x => x.Id);
                table.ForeignKey(
                    name: "FK_Weekregelingen_Klanten_KlantId",
                    column: x => x.KlantId,
                    principalTable: "Klanten",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Weekregelingen_KlantId_GeldigVanaf",
            table: "Weekregelingen",
            columns: new[] { "KlantId", "GeldigVanaf" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Weekregelingen");
    }
}
