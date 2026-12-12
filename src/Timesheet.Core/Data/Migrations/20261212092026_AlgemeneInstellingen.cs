using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261212092026_AlgemeneInstellingen : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Instellingen",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                DaghelftGrens = table.Column<TimeOnly>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Instellingen", x => x.Id);
            });

        migrationBuilder.InsertData(
            table: "Instellingen",
            columns: new[] { "Id", "DaghelftGrens" },
            values: new object[] { 1, new TimeOnly(12, 0, 0) });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Instellingen");
    }
}
