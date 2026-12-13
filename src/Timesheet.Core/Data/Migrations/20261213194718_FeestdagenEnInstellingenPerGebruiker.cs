using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Timesheet.Core.Data.Migrations;

/// <inheritdoc />
public partial class _20261213194718_FeestdagenEnInstellingenPerGebruiker : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Instellingen_GebruikerId",
            table: "Instellingen");

        migrationBuilder.DropPrimaryKey(
            name: "PK_FeestdagJaren",
            table: "FeestdagJaren");

        migrationBuilder.DropIndex(
            name: "IX_FeestdagJaren_GebruikerId",
            table: "FeestdagJaren");

        migrationBuilder.DropIndex(
            name: "IX_Feestdagen_Datum",
            table: "Feestdagen");

        migrationBuilder.DropIndex(
            name: "IX_Feestdagen_GebruikerId",
            table: "Feestdagen");

        migrationBuilder.AlterColumn<int>(
            name: "Id",
            table: "Instellingen",
            type: "INTEGER",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "INTEGER")
            .Annotation("Sqlite:Autoincrement", true);

        migrationBuilder.AddColumn<int>(
            name: "Id",
            table: "FeestdagJaren",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0)
            .Annotation("Sqlite:Autoincrement", true);

        migrationBuilder.AddPrimaryKey(
            name: "PK_FeestdagJaren",
            table: "FeestdagJaren",
            column: "Id");

        migrationBuilder.CreateIndex(
            name: "IX_Instellingen_GebruikerId",
            table: "Instellingen",
            column: "GebruikerId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FeestdagJaren_GebruikerId_Jaar",
            table: "FeestdagJaren",
            columns: new[] { "GebruikerId", "Jaar" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Feestdagen_GebruikerId_Datum",
            table: "Feestdagen",
            columns: new[] { "GebruikerId", "Datum" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Instellingen_GebruikerId",
            table: "Instellingen");

        migrationBuilder.DropPrimaryKey(
            name: "PK_FeestdagJaren",
            table: "FeestdagJaren");

        migrationBuilder.DropIndex(
            name: "IX_FeestdagJaren_GebruikerId_Jaar",
            table: "FeestdagJaren");

        migrationBuilder.DropIndex(
            name: "IX_Feestdagen_GebruikerId_Datum",
            table: "Feestdagen");

        migrationBuilder.DropColumn(
            name: "Id",
            table: "FeestdagJaren");

        migrationBuilder.AlterColumn<int>(
            name: "Id",
            table: "Instellingen",
            type: "INTEGER",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "INTEGER")
            .OldAnnotation("Sqlite:Autoincrement", true);

        migrationBuilder.AddPrimaryKey(
            name: "PK_FeestdagJaren",
            table: "FeestdagJaren",
            column: "Jaar");

        migrationBuilder.CreateIndex(
            name: "IX_Instellingen_GebruikerId",
            table: "Instellingen",
            column: "GebruikerId");

        migrationBuilder.CreateIndex(
            name: "IX_FeestdagJaren_GebruikerId",
            table: "FeestdagJaren",
            column: "GebruikerId");

        migrationBuilder.CreateIndex(
            name: "IX_Feestdagen_Datum",
            table: "Feestdagen",
            column: "Datum",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Feestdagen_GebruikerId",
            table: "Feestdagen",
            column: "GebruikerId");
    }
}
