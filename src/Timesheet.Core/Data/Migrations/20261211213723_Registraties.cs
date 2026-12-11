using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261211213723_Registraties : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Registraties",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ProjectId = table.Column<int>(type: "INTEGER", nullable: false),
                Datum = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Start = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                Stop = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                Omschrijving = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Registraties", x => x.Id);
                table.ForeignKey(
                    name: "FK_Registraties_Projecten_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projecten",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Registraties_Datum",
            table: "Registraties",
            column: "Datum");

        migrationBuilder.CreateIndex(
            name: "IX_Registraties_ProjectId",
            table: "Registraties",
            column: "ProjectId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Registraties");
    }
}
