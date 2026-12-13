using Timesheet.Core.Berekening;
using Timesheet.Core.Diensten;

namespace Timesheet.Tests;

public sealed class FeestdagenTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly FeestdagDienst _feestdagen;
    private readonly KlantDienst _klanten;
    private readonly RegistratieDienst _registraties;
    private readonly JaaroverzichtDienst _overzicht;

    public FeestdagenTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        _feestdagen = new FeestdagDienst(_db, _db.Standaardgebruiker);
        _klanten = new KlantDienst(_db, klok, _db.Standaardgebruiker);
        _registraties = new RegistratieDienst(_db, _db.Standaardgebruiker);
        _overzicht = new JaaroverzichtDienst(_db, klok, _db.Standaardgebruiker);
    }

    public void Dispose() => _db.Dispose();

    private async Task<(int Klant, int Project)> KlantMetProjectAsync(decimal weekuren = 40m)
    {
        var klant = (await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;
        await _klanten.WeekregelingToevoegenAsync(klant, new DateOnly(2026, 1, 1), weekuren);
        var project = (await _klanten.ProjectToevoegenAsync(klant, "Algemeen")).Waarde;
        return (klant, project);
    }

    private static DagOverzicht Dag(Jaaroverzicht overzicht, DateOnly datum) =>
        overzicht.Maanden[datum.Month - 1].Dagen[datum.Day - 1];

    [Fact]
    public async Task Op_een_feestdag_is_er_niets_te_presteren_en_de_week_wordt_korter()
    {
        var acme = await KlantMetProjectAsync(40m);
        var nationaleFeestdag = new DateOnly(2026, 7, 21); // dinsdag

        var overzicht = await _overzicht.BerekenAsync(2026);

        var dag = Dag(overzicht, nationaleFeestdag);
        Assert.Equal("Nationale feestdag", dag.FeestdagNaam);
        Assert.Empty(dag.Klanten);
        Assert.False(Dag(overzicht, nationaleFeestdag.AddDays(1)).IsFeestdag);
        var week = Enumerable.Range(0, 7).Select(i => Dag(overzicht, new DateOnly(2026, 7, 20).AddDays(i))); // ma 20 – zo 26/7
        Assert.Equal(32 * 60, week.SelectMany(d => d.Klanten).Where(k => k.KlantId == acme.Klant).Sum(k => k.TePresterenMinuten));
    }

    [Fact]
    public async Task Alle_tien_wettelijke_feestdagen_van_2026_worden_aangemaakt_bij_het_eerste_opvragen()
    {
        var feestdagen = await _feestdagen.VanJaarAsync(2026);

        Assert.Equal(
            [
                (new DateOnly(2026, 1, 1), "Nieuwjaar"),
                (new DateOnly(2026, 4, 6), "Paasmaandag"),
                (new DateOnly(2026, 5, 1), "Dag van de Arbeid"),
                (new DateOnly(2026, 5, 14), "O.L.H. Hemelvaart"),
                (new DateOnly(2026, 5, 25), "Pinkstermaandag"),
                (new DateOnly(2026, 7, 21), "Nationale feestdag"),
                (new DateOnly(2026, 8, 15), "O.L.V. Hemelvaart"),
                (new DateOnly(2026, 11, 1), "Allerheiligen"),
                (new DateOnly(2026, 11, 11), "Wapenstilstand"),
                (new DateOnly(2026, 12, 25), "Kerstmis"),
            ],
            feestdagen.Select(f => (f.Datum, f.Naam)));
    }

    [Theory]
    [InlineData(2024, "2024-04-01", "2024-05-09", "2024-05-20")] // Pasen 31/3
    [InlineData(2025, "2025-04-21", "2025-05-29", "2025-06-09")] // Pasen 20/4
    [InlineData(2026, "2026-04-06", "2026-05-14", "2026-05-25")] // Pasen 5/4
    [InlineData(2027, "2027-03-29", "2027-05-06", "2027-05-17")] // Pasen 28/3
    public async Task Feestdagen_afgeleid_van_Pasen_vallen_op_de_juiste_datum(
        int jaar, string paasmaandag, string hemelvaart, string pinkstermaandag)
    {
        var feestdagen = await _feestdagen.VanJaarAsync(jaar);

        Assert.Equal(DateOnly.Parse(paasmaandag), feestdagen.Single(f => f.Naam == "Paasmaandag").Datum);
        Assert.Equal(DateOnly.Parse(hemelvaart), feestdagen.Single(f => f.Naam == "O.L.H. Hemelvaart").Datum);
        Assert.Equal(DateOnly.Parse(pinkstermaandag), feestdagen.Single(f => f.Naam == "Pinkstermaandag").Datum);
    }

    [Fact]
    public async Task Verwijderde_feestdag_komt_niet_terug_bij_opnieuw_opvragen()
    {
        var wapenstilstand = (await _feestdagen.VanJaarAsync(2026)).Single(f => f.Naam == "Wapenstilstand");

        var resultaat = await _feestdagen.VerwijderenAsync(wapenstilstand.Id);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var feestdagen = await _feestdagen.VanJaarAsync(2026);
        Assert.Equal(9, feestdagen.Count);
        Assert.DoesNotContain(feestdagen, f => f.Datum == new DateOnly(2026, 11, 11));
    }

    [Fact]
    public async Task Opnieuw_toevoegen_zet_ontbrekende_wettelijke_feestdagen_terug_zonder_duplicaten()
    {
        var feestdagen = await _feestdagen.VanJaarAsync(2026);
        await _feestdagen.VerwijderenAsync(feestdagen.Single(f => f.Naam == "Wapenstilstand").Id);
        await _feestdagen.VerwijderenAsync(feestdagen.Single(f => f.Naam == "Kerstmis").Id);
        await _feestdagen.ToevoegenAsync(new DateOnly(2026, 11, 2), "Vervangdag");

        var resultaat = await _feestdagen.BelgischeOpnieuwToevoegenAsync(2026);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal(2, resultaat.Waarde);
        var nu = await _feestdagen.VanJaarAsync(2026);
        Assert.Equal(11, nu.Count);
        Assert.Contains(nu, f => (f.Datum, f.Naam) == (new DateOnly(2026, 11, 11), "Wapenstilstand"));
        Assert.Contains(nu, f => (f.Datum, f.Naam) == (new DateOnly(2026, 12, 25), "Kerstmis"));
        Assert.Contains(nu, f => f.Naam == "Vervangdag");

        Assert.Equal(0, (await _feestdagen.BelgischeOpnieuwToevoegenAsync(2026)).Waarde);
        Assert.Equal(11, (await _feestdagen.VanJaarAsync(2026)).Count);
    }

    [Fact]
    public async Task Feestdag_toevoegen_op_een_dag_met_registraties_mag_met_een_waarschuwing()
    {
        var acme = await KlantMetProjectAsync(40m);
        var dinsdag = new DateOnly(2026, 3, 10);
        await _registraties.ToevoegenAsync(new RegistratieInvoer(acme.Klant, acme.Project, dinsdag, new TimeOnly(9, 0), new TimeOnly(12, 0), "Analyse"));

        var resultaat = await _feestdagen.ToevoegenAsync(dinsdag, "Vervangdag");

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var waarschuwing = Assert.Single(resultaat.Waarschuwingen);
        Assert.Contains("10/03/2026", waarschuwing);
        Assert.Contains("AC 09:00–12:00 Analyse", waarschuwing);
        Assert.Single(await _registraties.VanDagAsync(dinsdag));

        var dag = Dag(await _overzicht.BerekenAsync(2026), dinsdag);
        Assert.Equal("Vervangdag", dag.FeestdagNaam);
        Assert.Equal(new KlantDag(acme.Klant, GepresteerdeMinuten: 180, TePresterenMinuten: 0), Assert.Single(dag.Klanten));
        var maart = (await _overzicht.BerekenAsync(2026)).Maanden[2].Totalen.Single();
        Assert.Equal((180, 21 * 480), (maart.GepresteerdeMinuten, maart.TePresterenMinuten)); // 22 weekdagen in maart, één feestdag
    }

    [Fact]
    public async Task Registreren_op_een_feestdag_mag_en_het_dagtotaal_meldt_de_feestdag()
    {
        var acme = await KlantMetProjectAsync(40m);
        var nationaleFeestdag = new DateOnly(2026, 7, 21);

        var resultaat = await _registraties.ToevoegenAsync(
            new RegistratieInvoer(acme.Klant, acme.Project, nationaleFeestdag, new TimeOnly(10, 0), new TimeOnly(11, 30), "Storing"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var dagTotaal = await _overzicht.DagTotaalAsync(nationaleFeestdag);
        Assert.Equal("Nationale feestdag", dagTotaal.Dag.FeestdagNaam);
        Assert.Equal(new KlantDag(acme.Klant, 90, 0), Assert.Single(dagTotaal.Dag.Klanten));
        Assert.False((await _overzicht.DagTotaalAsync(nationaleFeestdag.AddDays(1))).Dag.IsFeestdag);
    }

    [Fact]
    public async Task Registraties_van_een_dag_opvragen_maakt_de_feestdagen_van_dat_jaar_aan()
    {
        await _registraties.VanDagAsync(new DateOnly(2027, 3, 1));

        // 2026 wordt pas hierna aangemaakt: krijgt 2027 de oudste id's, dan maakte het registratiescherm het jaar aan.
        var feestdagen2026 = await _feestdagen.VanJaarAsync(2026);
        var feestdagen2027 = await _feestdagen.VanJaarAsync(2027);

        Assert.Equal(10, feestdagen2027.Count);
        Assert.True(feestdagen2027.Max(f => f.Id) < feestdagen2026.Min(f => f.Id),
            "De feestdagen van 2027 hadden al aangemaakt moeten zijn bij het opvragen van de registraties.");
    }

    [Fact]
    public async Task Feestdag_verwijderd_voor_het_jaaroverzicht_blijft_weg_in_het_jaaroverzicht()
    {
        var acme = await KlantMetProjectAsync(40m);
        var wapenstilstand = (await _feestdagen.VanJaarAsync(2026)).Single(f => f.Naam == "Wapenstilstand");
        await _feestdagen.VerwijderenAsync(wapenstilstand.Id);

        var dag = Dag(await _overzicht.BerekenAsync(2026), wapenstilstand.Datum);

        Assert.False(dag.IsFeestdag);
        Assert.Equal(new KlantDag(acme.Klant, 0, 480), Assert.Single(dag.Klanten)); // woensdag
    }

    [Fact]
    public async Task Feestdag_toevoegen_op_een_lege_dag_geeft_geen_waarschuwing()
    {
        var resultaat = await _feestdagen.ToevoegenAsync(new DateOnly(2026, 3, 10), "Vervangdag");

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Empty(resultaat.Waarschuwingen);
    }

    [Fact]
    public async Task Feestdag_aanpassen_verplaatst_en_hernoemt_hem()
    {
        var kerstmis = (await _feestdagen.VanJaarAsync(2026)).Single(f => f.Naam == "Kerstmis");

        var resultaat = await _feestdagen.AanpassenAsync(kerstmis.Id, new DateOnly(2026, 12, 24), "Kerstavond");

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var feestdagen = await _feestdagen.VanJaarAsync(2026);
        Assert.Equal((new DateOnly(2026, 12, 24), "Kerstavond"), (feestdagen[^1].Datum, feestdagen[^1].Naam));
        Assert.Equal(10, feestdagen.Count);
    }

    [Fact]
    public async Task Tweede_feestdag_op_dezelfde_datum_of_zonder_naam_wordt_geweigerd()
    {
        var feestdagen = await _feestdagen.VanJaarAsync(2026);

        var dubbel = await _feestdagen.ToevoegenAsync(new DateOnly(2026, 7, 21), "Nog een feest");
        var leeg = await _feestdagen.ToevoegenAsync(new DateOnly(2026, 7, 22), "  ");
        var verplaatst = await _feestdagen.AanpassenAsync(feestdagen[0].Id, new DateOnly(2026, 7, 21), "Nieuwjaar");

        Assert.Contains(dubbel.Fouten, f => f.Contains("Op 21/07/2026 staat al een feestdag: Nationale feestdag."));
        Assert.Contains(leeg.Fouten, f => f.Contains("naam", StringComparison.OrdinalIgnoreCase));
        Assert.False(verplaatst.Geslaagd);
        Assert.Equal(feestdagen, await _feestdagen.VanJaarAsync(2026));
    }
}
