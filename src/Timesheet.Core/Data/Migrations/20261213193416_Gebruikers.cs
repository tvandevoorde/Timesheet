using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261213193416_Gebruikers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // De vaste rij met de standaard daghelftgrens verdwijnt: zonder rij geldt dezelfde standaard, en een lege databank
        // heeft zo geen rij zonder eigenaar. Een aangepaste grens blijft staan en gaat naar de eigenaar van de bestaande gegevens.
        migrationBuilder.Sql("""DELETE FROM "Instellingen" WHERE "Id" = 1 AND "DaghelftGrens" = '12:00:00';""");

        migrationBuilder.AddColumn<int>(
            name: "GebruikerId",
            table: "Klanten",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "GebruikerId",
            table: "Instellingen",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "GebruikerId",
            table: "FeestdagJaren",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "GebruikerId",
            table: "Feestdagen",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "GebruikerId",
            table: "Afwezigheden",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Gebruikers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Email = table.Column<string>(type: "TEXT", maxLength: 320, nullable: false),
                AangemaaktOp = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Gebruikers", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Klanten_GebruikerId",
            table: "Klanten",
            column: "GebruikerId");

        migrationBuilder.CreateIndex(
            name: "IX_Instellingen_GebruikerId",
            table: "Instellingen",
            column: "GebruikerId");

        migrationBuilder.CreateIndex(
            name: "IX_FeestdagJaren_GebruikerId",
            table: "FeestdagJaren",
            column: "GebruikerId");

        migrationBuilder.CreateIndex(
            name: "IX_Feestdagen_GebruikerId",
            table: "Feestdagen",
            column: "GebruikerId");

        migrationBuilder.CreateIndex(
            name: "IX_Afwezigheden_GebruikerId",
            table: "Afwezigheden",
            column: "GebruikerId");

        migrationBuilder.CreateIndex(
            name: "IX_Gebruikers_Email",
            table: "Gebruikers",
            column: "Email",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Afwezigheden_Gebruikers_GebruikerId",
            table: "Afwezigheden",
            column: "GebruikerId",
            principalTable: "Gebruikers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Feestdagen_Gebruikers_GebruikerId",
            table: "Feestdagen",
            column: "GebruikerId",
            principalTable: "Gebruikers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_FeestdagJaren_Gebruikers_GebruikerId",
            table: "FeestdagJaren",
            column: "GebruikerId",
            principalTable: "Gebruikers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Instellingen_Gebruikers_GebruikerId",
            table: "Instellingen",
            column: "GebruikerId",
            principalTable: "Gebruikers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Klanten_Gebruikers_GebruikerId",
            table: "Klanten",
            column: "GebruikerId",
            principalTable: "Gebruikers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Afwezigheden_Gebruikers_GebruikerId",
            table: "Afwezigheden");

        migrationBuilder.DropForeignKey(
            name: "FK_Feestdagen_Gebruikers_GebruikerId",
            table: "Feestdagen");

        migrationBuilder.DropForeignKey(
            name: "FK_FeestdagJaren_Gebruikers_GebruikerId",
            table: "FeestdagJaren");

        migrationBuilder.DropForeignKey(
            name: "FK_Instellingen_Gebruikers_GebruikerId",
            table: "Instellingen");

        migrationBuilder.DropForeignKey(
            name: "FK_Klanten_Gebruikers_GebruikerId",
            table: "Klanten");

        migrationBuilder.DropTable(
            name: "Gebruikers");

        migrationBuilder.DropIndex(
            name: "IX_Klanten_GebruikerId",
            table: "Klanten");

        migrationBuilder.DropIndex(
            name: "IX_Instellingen_GebruikerId",
            table: "Instellingen");

        migrationBuilder.DropIndex(
            name: "IX_FeestdagJaren_GebruikerId",
            table: "FeestdagJaren");

        migrationBuilder.DropIndex(
            name: "IX_Feestdagen_GebruikerId",
            table: "Feestdagen");

        migrationBuilder.DropIndex(
            name: "IX_Afwezigheden_GebruikerId",
            table: "Afwezigheden");

        migrationBuilder.DropColumn(
            name: "GebruikerId",
            table: "Klanten");

        migrationBuilder.DropColumn(
            name: "GebruikerId",
            table: "Instellingen");

        migrationBuilder.DropColumn(
            name: "GebruikerId",
            table: "FeestdagJaren");

        migrationBuilder.DropColumn(
            name: "GebruikerId",
            table: "Feestdagen");

        migrationBuilder.DropColumn(
            name: "GebruikerId",
            table: "Afwezigheden");

        migrationBuilder.Sql("""INSERT OR IGNORE INTO "Instellingen" ("Id", "DaghelftGrens") VALUES (1, '12:00:00');""");
    }
}
