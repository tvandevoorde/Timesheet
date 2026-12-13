using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Timesheet.Core.Data;

namespace Timesheet.Tests;

/// <summary>
/// Een verse SQLite in-memory databank per test, met het echte schema (migraties).
/// </summary>
public sealed class TestDatabank : IDbContextFactory<TimesheetDbContext>, IDisposable
{
    /// <summary>De laatste migratie van v1, vóór er gebruikers bestonden.</summary>
    private const string LaatsteV1Migratie = "20261212111220_WeekregelingWerkdagen";

    private readonly SqliteConnection _verbinding;
    private readonly DbContextOptions<TimesheetDbContext> _opties;

    public TestDatabank() : this(totMigratie: null)
    {
    }

    private TestDatabank(string? totMigratie)
    {
        _verbinding = new SqliteConnection("Data Source=:memory:");
        _verbinding.Open();
        _opties = new DbContextOptionsBuilder<TimesheetDbContext>().UseSqlite(_verbinding).Options;
        Migreer(totMigratie);
    }

    /// <summary>Een databank op het schema van v1; vul ze met <see cref="VoerUit"/> en zet ze over met <see cref="Migreer"/>.</summary>
    public static TestDatabank OpV1Schema() => new(LaatsteV1Migratie);

    public TimesheetDbContext CreateDbContext() => new(_opties);

    private VasteGebruiker? _standaardgebruiker;

    /// <summary>De huidige gebruiker van dienst-tests die geen andere kiezen; aangemaakt bij het eerste gebruik.</summary>
    public VasteGebruiker Standaardgebruiker => _standaardgebruiker ??= VasteGebruiker.In(this);

    /// <summary>Migreert naar het huidige schema, zoals de app bij de opstart doet.</summary>
    public void Migreer() => Migreer(totMigratie: null);

    private void Migreer(string? totMigratie)
    {
        using var context = CreateDbContext();
        context.GetService<IMigrator>().Migrate(totMigratie);
    }

    /// <summary>Voert ruwe SQL uit, voor gegevens zoals een oudere versie van de app ze schreef.</summary>
    public void VoerUit(string sql)
    {
        using var commando = _verbinding.CreateCommand();
        commando.CommandText = sql;
        commando.ExecuteNonQuery();
    }

    private static readonly string[] TabellenMetGebruiker = ["Klanten", "Afwezigheden", "Feestdagen", "FeestdagJaren", "Instellingen"];

    /// <summary>Het aantal rijen in alle tabellen met een <b>Gebruiker</b> per rij, met of zonder ingevulde gebruiker.</summary>
    public Task<long> AantalRijenAsync() => TelAsync("1 = 1");

    /// <summary>Het aantal rijen zonder gebruiker (gegevens uit v1), over alle tabellen met een gebruiker per rij.</summary>
    public Task<long> AantalRijenZonderGebruikerAsync() => TelAsync("GebruikerId IS NULL");

    /// <summary>Het aantal rijen van één gebruiker, over alle tabellen met een gebruiker per rij.</summary>
    public Task<long> AantalRijenVanAsync(int gebruikerId) => TelAsync($"GebruikerId = {gebruikerId}");

    private async Task<long> TelAsync(string voorwaarde)
    {
        await using var commando = _verbinding.CreateCommand();
        commando.CommandText = "SELECT " + string.Join(" + ", TabellenMetGebruiker.Select(t => $"(SELECT COUNT(*) FROM {t} WHERE {voorwaarde})"));
        return (long)(await commando.ExecuteScalarAsync())!;
    }

    public void Dispose() => _verbinding.Dispose();
}
