using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;

namespace Timesheet.Tests;

/// <summary>
/// Een v1-databank (alle gegevens zonder eigenaar) gaat zonder verlies over: bij de opstart krijgt de gebruiker uit
/// <c>Timesheet:EigenaarBestaandeGegevens</c> alle rijen zonder eigenaar.
/// </summary>
public sealed class BestaandeGegevensTests : IDisposable
{
    private const string Eigenaar = "eigenaar@voorbeeld.be";
    private readonly VasteKlok _klok = VasteKlok.Op(2026, 2, 10);
    private TestDatabank _db = new();

    public void Dispose() => _db.Dispose();

    private BestaandeGegevensToewijzing Toewijzing => new(_db, _klok);

    /// <summary>Een databank op het laatste v1-schema met gegevens zoals de v1-app ze schreef, daarna gemigreerd naar het huidige schema.</summary>
    private void V1DatabankMetGegevens()
    {
        _db.Dispose();
        _db = TestDatabank.OpV1Schema();
        _db.VoerUit("""
            INSERT INTO Klanten (Id, Naam, Code, Kleur, Gearchiveerd) VALUES (1, 'Acme', 'AC', '#1f77b4', 0);
            INSERT INTO Projecten (Id, KlantId, Naam, Gearchiveerd) VALUES (1, 1, 'Algemeen', 0);
            INSERT INTO Weekregelingen (Id, KlantId, GeldigVanaf, WeekMinuten, Werkdagen) VALUES (1, 1, '2026-01-01', 2400, 31);
            INSERT INTO Registraties (Id, ProjectId, Datum, Start, Stop, Omschrijving) VALUES (1, 1, '2026-02-09', '09:00:00', '12:00:00', 'Analyse');
            INSERT INTO Afwezigheden (Id, Datum, Soort, Deel, KlantId) VALUES (1, '2026-02-11', 'Verlof', 'HeleDag', NULL);
            INSERT INTO FeestdagJaren (Jaar) VALUES (2026);
            INSERT INTO Feestdagen (Id, Datum, Naam) VALUES (1, '2026-01-01', 'Nieuwjaar');
            INSERT INTO Feestdagen (Id, Datum, Naam) VALUES (2, '2026-02-13', 'Brugdag');
            UPDATE Instellingen SET DaghelftGrens = '13:00:00' WHERE Id = 1;
            """);
        _db.Migreer();
    }

    [Fact]
    public async Task Een_v1_databank_gaat_zonder_verlies_over_naar_de_eigenaar()
    {
        V1DatabankMetGegevens();

        await Toewijzing.ToewijzenAsync(Eigenaar);

        var eigenaar = VasteGebruiker.Bestaand(_db, Eigenaar);
        var klant = Assert.Single(await new KlantDienst(_db, _klok, eigenaar).LijstAsync());
        Assert.Equal(("Acme", "AC"), (klant.Naam, klant.Code));
        Assert.Equal(40 * 60, klant.HuidigeWeekMinuten);
        Assert.Single(await new RegistratieDienst(_db, eigenaar).VanDagAsync(new DateOnly(2026, 2, 9)));
        Assert.Single(await new AfwezigheidDienst(_db, eigenaar).VanJaarAsync(2026));
        Assert.Contains(await new FeestdagDienst(_db, eigenaar).VanJaarAsync(2026), f => f.Naam == "Brugdag");
        Assert.DoesNotContain(await new FeestdagDienst(_db, eigenaar).VanJaarAsync(2026), f => f.Naam == "Paasmaandag");
        Assert.Equal(new TimeOnly(13, 0), await new InstellingenDienst(_db, eigenaar).DaghelftGrensAsync());
        Assert.Equal(0, await _db.ZonderEigenaarAsync());
        Assert.Equal(await _db.AantalRijenVanAsync(eigenaar.Id), await _db.AantalEigenaarRijenAsync());
    }

    [Fact]
    public async Task Een_tweede_toewijzing_verandert_niets()
    {
        V1DatabankMetGegevens();
        await Toewijzing.ToewijzenAsync(Eigenaar);

        var tweede = await Toewijzing.ToewijzenAsync("iemand@voorbeeld.be");

        Assert.Equal(0, tweede);
        Assert.Equal(await _db.AantalEigenaarRijenAsync(), await _db.AantalRijenVanAsync(VasteGebruiker.Bestaand(_db, Eigenaar).Id));
        await using var context = _db.CreateDbContext();
        Assert.False(await context.Gebruikers.AnyAsync(g => g.Email == "iemand@voorbeeld.be"));
    }

    [Fact]
    public async Task Het_adres_wordt_genormaliseerd_en_een_bestaande_gebruiker_krijgt_de_gegevens()
    {
        V1DatabankMetGegevens();
        var bestaand = VasteGebruiker.In(_db, Eigenaar);

        await Toewijzing.ToewijzenAsync("  Eigenaar@Voorbeeld.BE ");

        await using var context = _db.CreateDbContext();
        Assert.Equal(1, await context.Gebruikers.CountAsync());
        Assert.Equal(await _db.AantalEigenaarRijenAsync(), await _db.AantalRijenVanAsync(bestaand.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Gegevens_zonder_eigenaar_zonder_adres_geven_een_duidelijke_fout(string? adres)
    {
        V1DatabankMetGegevens();

        var fout = await Assert.ThrowsAsync<InvalidOperationException>(() => Toewijzing.ToewijzenAsync(adres));

        Assert.Contains("Timesheet:EigenaarBestaandeGegevens", fout.Message);
        Assert.Contains("zonder eigenaar", fout.Message);
    }

    [Fact]
    public async Task Een_lege_databank_heeft_geen_adres_nodig()
    {
        var toegewezen = await Toewijzing.ToewijzenAsync(null);

        Assert.Equal(0, toegewezen);
    }

    [Fact]
    public async Task Gegevens_die_via_de_diensten_ontstaan_hebben_meteen_een_eigenaar()
    {
        var gebruiker = VasteGebruiker.In(_db);
        var klanten = new KlantDienst(_db, _klok, gebruiker);
        var klant = (await klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;
        await klanten.ProjectToevoegenAsync(klant, "Algemeen");
        await new FeestdagDienst(_db, gebruiker).ToevoegenAsync(new DateOnly(2026, 2, 13), "Brugdag");
        await new AfwezigheidDienst(_db, gebruiker).ToevoegenAsync(
            new AfwezigheidInvoer(AfwezigheidSoort.Verlof, new DateOnly(2026, 2, 11), new DateOnly(2026, 2, 11)));
        await new InstellingenDienst(_db, gebruiker).DaghelftGrensAanpassenAsync(new TimeOnly(13, 0));

        var toegewezen = await Toewijzing.ToewijzenAsync(null);

        Assert.Equal(0, toegewezen);
    }
}
