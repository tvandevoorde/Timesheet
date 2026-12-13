using Timesheet.Core.Berekening;
using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;
using Timesheet.Core.Weergave;

namespace Timesheet.Tests;

public sealed class DaghelftenTests : IDisposable
{
    private static readonly DateOnly Maandag = new(2026, 2, 2);
    private static readonly DateOnly Dinsdag = new(2026, 2, 3);

    private readonly TestDatabank _db = new();
    private readonly AfwezigheidDienst _afwezigheden;
    private readonly KlantDienst _klanten;
    private readonly RegistratieDienst _registraties;
    private readonly JaaroverzichtDienst _overzicht;
    private readonly InstellingenDienst _instellingen;

    public DaghelftenTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        _afwezigheden = new AfwezigheidDienst(_db, _db.Standaardgebruiker);
        _klanten = new KlantDienst(_db, klok, _db.Standaardgebruiker);
        _registraties = new RegistratieDienst(_db, _db.Standaardgebruiker);
        _overzicht = new JaaroverzichtDienst(_db, klok, _db.Standaardgebruiker);
        _instellingen = new InstellingenDienst(_db, _db.Standaardgebruiker);
    }

    public void Dispose() => _db.Dispose();

    private async Task<(int Klant, int Project)> KlantMetProjectAsync(string naam, string code, decimal weekuren)
    {
        var klant = (await _klanten.AanmakenAsync(new KlantInvoer(naam, code, "#1f77b4"))).Waarde;
        await _klanten.WeekregelingToevoegenAsync(klant, new DateOnly(2026, 1, 1), weekuren);
        var project = (await _klanten.ProjectToevoegenAsync(klant, "Algemeen")).Waarde;
        return (klant, project);
    }

    private static AfwezigheidInvoer Invoer(AfwezigheidSoort soort, DateOnly datum, AfwezigheidDeel deel) => new(soort, datum, datum, deel);

    private static RegistratieInvoer Registratie((int Klant, int Project) klant, DateOnly datum, int startUur, int startMinuut, int stopUur, int stopMinuut) =>
        new(klant.Klant, klant.Project, datum, new TimeOnly(startUur, startMinuut), new TimeOnly(stopUur, stopMinuut), "Werk");

    private static void AssertGeslaagd(Resultaat resultaat) => Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));

    [Fact]
    public async Task Verlof_in_de_voormiddag_met_een_registratie_in_de_namiddag_geeft_4_00_op_3_48()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));
        AssertGeslaagd(await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 13, 0, 17, 0)));

        var dag = (await _overzicht.DagTotaalAsync(Dinsdag)).Dag;

        var klantDag = Assert.Single(dag.Klanten);
        Assert.Equal((240, 228), (klantDag.GepresteerdeMinuten, klantDag.TePresterenMinuten));
        Assert.Equal([new DagAfwezigheid(AfwezigheidSoort.Verlof, AfwezigheidDeel.Voormiddag)], dag.Afwezigheden);
        Assert.Null(dag.HeleDagAfwezigheid);
    }

    [Theory]
    [InlineData(AfwezigheidDeel.Voormiddag, 457 - 229)]
    [InlineData(AfwezigheidDeel.Namiddag, 457 - 228)]
    public async Task Bij_een_basis_met_oneven_minuten_telt_de_voormiddag_229_en_de_namiddag_228(AfwezigheidDeel deel, int tePresteren)
    {
        // 38,1 u = 2286 min per week → 457 min per dag.
        await KlantMetProjectAsync("Acme", "AC", 38.1m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, Dinsdag, deel)));

        var dag = (await _overzicht.DagTotaalAsync(Dinsdag)).Dag;

        Assert.Equal(tePresteren, Assert.Single(dag.Klanten).TePresterenMinuten);
    }

    [Fact]
    public async Task Voormiddag_en_namiddag_op_dezelfde_dag_mag_en_laat_niets_te_presteren()
    {
        await KlantMetProjectAsync("Acme", "AC", 38.1m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Opleiding, Dinsdag, AfwezigheidDeel.Voormiddag)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Namiddag)));

        var dag = (await _overzicht.DagTotaalAsync(Dinsdag)).Dag;

        Assert.Empty(dag.Klanten);
        Assert.Equal(
            [new DagAfwezigheid(AfwezigheidSoort.Opleiding, AfwezigheidDeel.Voormiddag), new DagAfwezigheid(AfwezigheidSoort.Verlof, AfwezigheidDeel.Namiddag)],
            dag.Afwezigheden);
    }

    private async Task AssertGeweigerdAsync(AfwezigheidInvoer invoer, params string[] verwachtInFout)
    {
        var voor = await _afwezigheden.VanJaarAsync(invoer.Van.Year);

        var resultaat = await _afwezigheden.ToevoegenAsync(invoer);

        Assert.False(resultaat.Geslaagd);
        var fouten = string.Join(" ", resultaat.Fouten);
        Assert.All(verwachtInFout, verwacht => Assert.Contains(verwacht, fouten));
        Assert.Equal(voor, await _afwezigheden.VanJaarAsync(invoer.Van.Year));
    }

    [Fact]
    public async Task Tweede_voormiddag_op_dezelfde_dag_wordt_geweigerd()
    {
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Ziekte, Dinsdag, AfwezigheidDeel.Voormiddag), "03/02/2026", "Verlof, voormiddag");
    }

    [Fact]
    public async Task Voormiddag_op_een_dag_met_een_hele_dag_wordt_geweigerd()
    {
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.HeleDag)));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Ziekte, Dinsdag, AfwezigheidDeel.Voormiddag), "03/02/2026", "Verlof");
    }

    [Fact]
    public async Task Hele_dag_op_een_dag_met_een_namiddag_wordt_geweigerd()
    {
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Opleiding, Dinsdag, AfwezigheidDeel.Namiddag)));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.HeleDag), "03/02/2026", "Opleiding, namiddag");
    }

    [Theory]
    [InlineData(AfwezigheidDeel.Voormiddag)]
    [InlineData(AfwezigheidDeel.Namiddag)]
    public async Task Daghelft_bij_een_periode_wordt_geweigerd(AfwezigheidDeel deel) =>
        await AssertGeweigerdAsync(new AfwezigheidInvoer(AfwezigheidSoort.Verlof, Maandag, Dinsdag, deel), "van = tot");

    [Fact]
    public async Task Een_onbekend_deel_wordt_geweigerd() =>
        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, (AfwezigheidDeel)99), "Kies een deel");

    [Fact]
    public async Task Aanpassen_naar_een_onbekend_deel_wordt_geweigerd()
    {
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));
        var id = Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Id;

        var resultaat = await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Verlof, Dinsdag, (AfwezigheidDeel)99));

        Assert.Contains("Kies een deel", string.Join(" ", resultaat.Fouten));
        Assert.Equal(AfwezigheidDeel.Voormiddag, Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Deel);
    }

    [Fact]
    public async Task Voormiddag_op_een_dag_met_een_registratie_in_de_voormiddag_wordt_geweigerd_met_die_registratie()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 9, 0, 10, 0)));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag), "03/02/2026", "AC 09:00–10:00 Werk");
    }

    [Fact]
    public async Task Voormiddag_op_een_dag_met_een_registratie_in_de_namiddag_mag()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 13, 0, 14, 0)));

        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));
    }

    [Fact]
    public async Task Namiddag_op_een_dag_met_een_registratie_over_de_grens_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 11, 0, 12, 30)));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Namiddag), "AC 11:00–12:30 Werk");
    }

    [Fact]
    public async Task Namiddag_naast_een_voormiddag_wordt_geweigerd_als_er_nog_registraties_staan()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));
        AssertGeslaagd(await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 13, 0, 14, 0)));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Ziekte, Dinsdag, AfwezigheidDeel.Namiddag), "AC 13:00–14:00 Werk");
    }

    [Fact]
    public async Task Aanpassen_kan_het_deel_wijzigen_en_volgt_dezelfde_regels()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 13, 0, 14, 0)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));
        var id = Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Id;

        var naarNamiddag = await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Namiddag));
        var naarMaandagNamiddag = await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Ziekte, Maandag, AfwezigheidDeel.Namiddag));

        Assert.Contains("AC 13:00–14:00 Werk", string.Join(" ", naarNamiddag.Fouten));
        AssertGeslaagd(naarMaandagNamiddag);
        var afwezigheid = Assert.Single(await _afwezigheden.VanJaarAsync(2026));
        Assert.Equal((Maandag, AfwezigheidSoort.Ziekte, AfwezigheidDeel.Namiddag), (afwezigheid.Datum, afwezigheid.Soort, afwezigheid.Deel));
    }

    [Fact]
    public async Task Totaal_per_soort_telt_een_halve_dag_als_0_5()
    {
        // 12 hele dagen verlof in februari 2026 (2 tot 17 februari, weekends overgeslagen) en één voormiddag.
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(new AfwezigheidInvoer(AfwezigheidSoort.Verlof, Maandag, new DateOnly(2026, 2, 17))));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, new DateOnly(2026, 2, 18), AfwezigheidDeel.Voormiddag)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, new DateOnly(2026, 2, 18), AfwezigheidDeel.Namiddag)));

        var totalen = await _afwezigheden.TotalenAsync(2026);

        Assert.Equal([(AfwezigheidSoort.Ziekte, 0.5m), (AfwezigheidSoort.Verlof, 12.5m)], totalen.Select(t => (t.Soort, t.Dagen)));
        Assert.Equal("12,5 dagen", Afwezigheidsweergave.Dagen(totalen[1].Dagen));
    }

    [Fact]
    public async Task Het_registratiescherm_meldt_een_afwezige_voormiddag_met_de_ingestelde_grens()
    {
        AssertGeslaagd(await _instellingen.DaghelftGrensAanpassenAsync(new TimeOnly(12, 30)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));

        var melding = Afwezigheidsweergave.Melding(await _overzicht.DagTotaalAsync(Dinsdag));

        Assert.Equal("Op deze dag ben je in de voormiddag afwezig (Verlof); een registratie moet om of na 12:30 starten.", melding);
    }

    [Fact]
    public async Task Het_registratiescherm_meldt_een_afwezige_namiddag()
    {
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, Dinsdag, AfwezigheidDeel.Namiddag)));

        var melding = Afwezigheidsweergave.Melding(await _overzicht.DagTotaalAsync(Dinsdag));

        Assert.Equal("Op deze dag ben je in de namiddag afwezig (Ziekte); een registratie moet om of vóór 12:00 eindigen.", melding);
    }

    [Fact]
    public async Task Het_registratiescherm_meldt_voormiddag_en_namiddag_samen_als_de_hele_dag()
    {
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Opleiding, Dinsdag, AfwezigheidDeel.Voormiddag)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Namiddag)));

        var melding = Afwezigheidsweergave.Melding(await _overzicht.DagTotaalAsync(Dinsdag));

        Assert.Equal(
            "Op deze dag ben je de hele dag afwezig (Opleiding, voormiddag; Verlof, namiddag); daarop kunnen geen registraties ingevoerd worden.",
            melding);
    }

    [Fact]
    public async Task Het_registratiescherm_meldt_niets_zonder_afwezigheid() =>
        Assert.Null(Afwezigheidsweergave.Melding(await _overzicht.DagTotaalAsync(Dinsdag)));

    [Fact]
    public async Task De_daghelftgrens_staat_standaard_op_12_00()
    {
        Assert.Equal(new TimeOnly(12, 0), await _instellingen.DaghelftGrensAsync());
    }

    [Fact]
    public async Task De_daghelftgrens_aanpassen_in_stappen_van_5_minuten()
    {
        AssertGeslaagd(await _instellingen.DaghelftGrensAanpassenAsync(new TimeOnly(12, 35)));

        Assert.Equal(new TimeOnly(12, 35), await _instellingen.DaghelftGrensAsync());
    }

    [Fact]
    public async Task Een_daghelftgrens_buiten_de_stappen_van_5_minuten_of_leeg_wordt_geweigerd()
    {
        var buitenStap = await _instellingen.DaghelftGrensAanpassenAsync(new TimeOnly(12, 33));
        var leeg = await _instellingen.DaghelftGrensAanpassenAsync(null);

        Assert.Contains("5 minuten", string.Join(" ", buitenStap.Fouten));
        Assert.Contains("verplicht", string.Join(" ", leeg.Fouten));
        Assert.Equal(new TimeOnly(12, 0), await _instellingen.DaghelftGrensAsync());
    }

    [Theory]
    [InlineData(11, 0, 13, 0, false)]
    [InlineData(11, 55, 12, 0, false)]
    [InlineData(12, 0, 13, 0, true)]
    [InlineData(13, 0, 17, 0, true)]
    public async Task Voormiddag_afwezig_laat_alleen_registraties_toe_die_op_of_na_de_grens_starten(
        int startUur, int startMinuut, int stopUur, int stopMinuut, bool toegestaan)
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));

        var resultaat = await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, startUur, startMinuut, stopUur, stopMinuut));

        Assert.Equal(toegestaan, resultaat.Geslaagd);
        if (!toegestaan)
            Assert.Contains(resultaat.Fouten, f => f.Contains("voormiddag") && f.Contains("12:00"));
    }

    [Theory]
    [InlineData(8, 0, 12, 0, true)]
    [InlineData(8, 0, 12, 5, false)]
    [InlineData(12, 0, 13, 0, false)]
    public async Task Namiddag_afwezig_laat_alleen_registraties_toe_die_op_of_voor_de_grens_eindigen(
        int startUur, int startMinuut, int stopUur, int stopMinuut, bool toegestaan)
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Namiddag)));

        var resultaat = await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, startUur, startMinuut, stopUur, stopMinuut));

        Assert.Equal(toegestaan, resultaat.Geslaagd);
        if (!toegestaan)
            Assert.Contains(resultaat.Fouten, f => f.Contains("namiddag") && f.Contains("12:00"));
    }

    [Fact]
    public async Task Voormiddag_en_namiddag_afwezig_weigert_elke_registratie()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, Dinsdag, AfwezigheidDeel.Namiddag)));

        var resultaat = await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 12, 0, 12, 5));

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("Verlof") && f.Contains("Ziekte"));
        Assert.Empty(await _registraties.VanDagAsync(Dinsdag));
    }

    [Fact]
    public async Task Een_grens_op_12_30_verandert_de_controle_voor_nieuwe_registraties()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Voormiddag)));
        AssertGeslaagd(await _instellingen.DaghelftGrensAanpassenAsync(new TimeOnly(12, 30)));

        var voorDeGrens = await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 12, 0, 13, 0));
        var opDeGrens = await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 12, 30, 13, 0));

        Assert.False(voorDeGrens.Geslaagd);
        Assert.Contains(voorDeGrens.Fouten, f => f.Contains("12:30"));
        AssertGeslaagd(opDeGrens);
    }

    [Fact]
    public async Task De_grens_aanpassen_controleert_bestaande_registraties_niet_opnieuw()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 38m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.Namiddag)));
        AssertGeslaagd(await _registraties.ToevoegenAsync(Registratie(acme, Dinsdag, 8, 0, 12, 0)));

        AssertGeslaagd(await _instellingen.DaghelftGrensAanpassenAsync(new TimeOnly(11, 30)));

        Assert.Equal(new TimeOnly(12, 0), Assert.Single(await _registraties.VanDagAsync(Dinsdag)).Stop);
    }
}
