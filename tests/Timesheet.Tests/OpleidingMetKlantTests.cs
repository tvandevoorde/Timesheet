using Timesheet.Core.Berekening;
using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

/// <summary>Ticket 08: een opleiding met een klant telt voor die klant als gepresteerd, voor de andere klanten valt ze weg.</summary>
public sealed class OpleidingMetKlantTests : IDisposable
{
    private static readonly DateOnly Dinsdag = new(2026, 2, 3);

    private readonly TestDatabank _db = new();
    private readonly AfwezigheidDienst _afwezigheden;
    private readonly KlantDienst _klanten;
    private readonly RegistratieDienst _registraties;
    private readonly JaaroverzichtDienst _overzicht;

    public OpleidingMetKlantTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        _afwezigheden = new AfwezigheidDienst(_db, _db.Standaardgebruiker);
        _klanten = new KlantDienst(_db, klok, _db.Standaardgebruiker);
        _registraties = new RegistratieDienst(_db, _db.Standaardgebruiker);
        _overzicht = new JaaroverzichtDienst(_db, klok, _db.Standaardgebruiker);
    }

    public void Dispose() => _db.Dispose();

    private async Task<(int Klant, int Project)> KlantMetProjectAsync(string naam, string code, decimal weekuren)
    {
        var klant = (await _klanten.AanmakenAsync(new KlantInvoer(naam, code, "#1f77b4"))).Waarde;
        await _klanten.WeekregelingToevoegenAsync(klant, new DateOnly(2026, 1, 1), weekuren);
        var project = (await _klanten.ProjectToevoegenAsync(klant, "Algemeen")).Waarde;
        return (klant, project);
    }

    private static AfwezigheidInvoer Opleiding(DateOnly datum, AfwezigheidDeel deel, int? klantId) =>
        new(AfwezigheidSoort.Opleiding, datum, datum, deel, klantId);

    private static void AssertGeslaagd(Resultaat resultaat) => Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));

    private async Task<Dictionary<int, (int GepresteerdeMinuten, int TePresterenMinuten)>> DagAsync(DateOnly datum) =>
        (await _overzicht.DagTotaalAsync(datum)).Dag.Klanten.ToDictionary(k => k.KlantId, k => (k.GepresteerdeMinuten, k.TePresterenMinuten));

    [Fact]
    public async Task Hele_dag_opleiding_met_klant_A_geeft_A_8_00_op_8_00_en_B_niets_te_presteren()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        var b = await KlantMetProjectAsync("Beta", "B", 16m);

        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant)));

        var dag = await DagAsync(Dinsdag);
        Assert.Equal((480, 480), dag[a.Klant]);
        Assert.False(dag.ContainsKey(b.Klant));
    }

    [Fact]
    public async Task Opleiding_in_de_voormiddag_met_klant_A_geeft_A_4_00_gepresteerd_en_B_de_helft_te_presteren()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        var b = await KlantMetProjectAsync("Beta", "B", 16m);

        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.Voormiddag, a.Klant)));

        var dag = await DagAsync(Dinsdag);
        Assert.Equal((240, 480), dag[a.Klant]);
        Assert.Equal((0, 96), dag[b.Klant]);
    }

    [Fact]
    public async Task Opleiding_in_de_namiddag_met_klant_A_en_een_registratie_in_de_voormiddag_telt_beide_als_gepresteerd()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.Namiddag, a.Klant)));
        AssertGeslaagd(await _registraties.ToevoegenAsync(
            new RegistratieInvoer(a.Klant, a.Project, Dinsdag, new TimeOnly(8, 0), new TimeOnly(12, 0), "Werk")));

        Assert.Equal((480, 480), (await DagAsync(Dinsdag))[a.Klant]);
    }

    [Fact]
    public async Task Opleiding_zonder_klant_laat_voor_alle_klanten_niets_te_presteren()
    {
        await KlantMetProjectAsync("Acme", "A", 40m);
        await KlantMetProjectAsync("Beta", "B", 16m);

        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, klantId: null)));

        Assert.Empty(await DagAsync(Dinsdag));
    }

    private async Task AssertGeweigerdAsync(AfwezigheidInvoer invoer, string verwachtInFout)
    {
        var resultaat = await _afwezigheden.ToevoegenAsync(invoer);

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(verwachtInFout, string.Join(" ", resultaat.Fouten));
        Assert.Empty(await _afwezigheden.VanJaarAsync(2026));
    }

    [Theory]
    [InlineData(AfwezigheidSoort.Ziekte)]
    [InlineData(AfwezigheidSoort.Verlof)]
    public async Task Klant_bij_ziekte_of_verlof_wordt_geweigerd(AfwezigheidSoort soort)
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);

        await AssertGeweigerdAsync(new AfwezigheidInvoer(soort, Dinsdag, Dinsdag, AfwezigheidDeel.HeleDag, a.Klant), "alleen bij een opleiding");
    }

    [Fact]
    public async Task Gearchiveerde_klant_bij_een_opleiding_wordt_geweigerd()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        AssertGeslaagd(await _klanten.ArchiverenAsync(a.Klant, gearchiveerd: true));

        await AssertGeweigerdAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant), "gearchiveerd");
    }

    [Fact]
    public async Task De_klant_staat_in_de_lijst_en_is_aan_te_passen()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        var b = await KlantMetProjectAsync("Beta", "B", 16m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant)));
        var opleiding = Assert.Single(await _afwezigheden.VanJaarAsync(2026));
        Assert.Equal((a.Klant, "A"), (opleiding.KlantId, opleiding.KlantCode));

        AssertGeslaagd(await _afwezigheden.AanpassenAsync(opleiding.Id, new AfwezigheidAanpassing(AfwezigheidSoort.Opleiding, Dinsdag, AfwezigheidDeel.HeleDag, b.Klant)));

        var aangepast = Assert.Single(await _afwezigheden.VanJaarAsync(2026));
        Assert.Equal((b.Klant, "B"), (aangepast.KlantId, aangepast.KlantCode));
        var dag = await DagAsync(Dinsdag);
        Assert.Equal((192, 192), dag[b.Klant]);
        Assert.False(dag.ContainsKey(a.Klant));
    }

    [Fact]
    public async Task Aanpassen_zonder_klant_haalt_de_klant_weg()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant)));
        var id = Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Id;

        AssertGeslaagd(await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Opleiding, Dinsdag, AfwezigheidDeel.HeleDag, KlantId: null)));

        Assert.Null(Assert.Single(await _afwezigheden.VanJaarAsync(2026)).KlantId);
        Assert.Empty(await DagAsync(Dinsdag));
    }

    [Fact]
    public async Task Aanpassen_naar_verlof_met_een_klant_wordt_geweigerd()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant)));
        var id = Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Id;

        var resultaat = await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.HeleDag, a.Klant));

        Assert.Contains("alleen bij een opleiding", string.Join(" ", resultaat.Fouten));
        Assert.Equal(AfwezigheidSoort.Opleiding, Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Soort);
    }

    [Fact]
    public async Task Een_opleiding_behoudt_haar_intussen_gearchiveerde_klant_maar_kan_er_niet_naartoe_wisselen()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        var b = await KlantMetProjectAsync("Beta", "B", 16m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag.AddDays(1), AfwezigheidDeel.HeleDag, b.Klant)));
        AssertGeslaagd(await _klanten.ArchiverenAsync(a.Klant, gearchiveerd: true));
        var lijst = await _afwezigheden.VanJaarAsync(2026);

        var zelfdeKlant = await _afwezigheden.AanpassenAsync(lijst[0].Id, new AfwezigheidAanpassing(AfwezigheidSoort.Opleiding, Dinsdag, AfwezigheidDeel.Voormiddag, a.Klant));
        var naarGearchiveerd = await _afwezigheden.AanpassenAsync(lijst[1].Id, new AfwezigheidAanpassing(AfwezigheidSoort.Opleiding, Dinsdag.AddDays(1), AfwezigheidDeel.HeleDag, a.Klant));

        AssertGeslaagd(zelfdeKlant);
        Assert.Contains("gearchiveerd", string.Join(" ", naarGearchiveerd.Fouten));
        Assert.Equal([a.Klant, b.Klant], (await _afwezigheden.VanJaarAsync(2026)).Select(x => x.KlantId));
    }

    [Fact]
    public async Task Kiesbare_klanten_zijn_de_actieve_klanten_en_bij_aanpassen_ook_de_gearchiveerde_klant_van_die_opleiding()
    {
        var b = await KlantMetProjectAsync("Beta", "B", 16m);
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        var c = await KlantMetProjectAsync("Gamma", "C", 8m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag.AddDays(1), AfwezigheidDeel.HeleDag, b.Klant)));
        AssertGeslaagd(await _klanten.ArchiverenAsync(a.Klant, gearchiveerd: true));
        AssertGeslaagd(await _klanten.ArchiverenAsync(c.Klant, gearchiveerd: true));
        var lijst = await _afwezigheden.VanJaarAsync(2026);

        var nieuw = await _afwezigheden.KiesbareKlantenAsync();
        var opleidingMetA = await _afwezigheden.KiesbareKlantenAsync(lijst[0].Id);
        var opleidingMetB = await _afwezigheden.KiesbareKlantenAsync(lijst[1].Id);

        Assert.Equal([new KlantKeuze(b.Klant, "B", "Beta")], nieuw);
        Assert.Equal([new KlantKeuze(a.Klant, "A", "Acme", Gearchiveerd: true), new KlantKeuze(b.Klant, "B", "Beta")], opleidingMetA);
        Assert.Equal(nieuw, opleidingMetB);
    }

    [Fact]
    public async Task Het_maandtotaal_van_A_bevat_de_opleidingsuren_en_dat_van_B_niet_de_opleidingsdag()
    {
        // Februari 2026: 20 werkdagen, geen feestdagen. A 40 u → 160:00, B 16 u → 64:00.
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        var b = await KlantMetProjectAsync("Beta", "B", 16m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant)));
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag.AddDays(1), AfwezigheidDeel.Voormiddag, a.Klant)));
        AssertGeslaagd(await _registraties.ToevoegenAsync(
            new RegistratieInvoer(a.Klant, a.Project, Dinsdag.AddDays(1), new TimeOnly(13, 0), new TimeOnly(15, 0), "Werk")));

        var februari = (await _overzicht.BerekenAsync(2026)).Maanden.Single(m => m.Maand == 2);

        var totalen = februari.Totalen.ToDictionary(t => t.KlantId, t => (t.GepresteerdeMinuten, t.TePresterenMinuten));
        Assert.Equal((8 * 60 + 4 * 60 + 2 * 60, 160 * 60), totalen[a.Klant]);
        Assert.Equal((0, 64 * 60 - 192 - 96), totalen[b.Klant]);
    }

    [Fact]
    public async Task Registratie_voor_klant_A_op_een_hele_dag_opleiding_met_A_wordt_geweigerd()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant)));

        var resultaat = await _registraties.ToevoegenAsync(
            new RegistratieInvoer(a.Klant, a.Project, Dinsdag, new TimeOnly(18, 0), new TimeOnly(19, 0), "Avondwerk"));

        Assert.False(resultaat.Geslaagd);
        Assert.Contains("Opleiding", string.Join(" ", resultaat.Fouten));
        Assert.Empty(await _registraties.VanDagAsync(Dinsdag));
    }

    [Theory]
    [InlineData(9, 0, 10, 0, false)]
    [InlineData(13, 0, 17, 0, true)]
    public async Task Registratie_voor_klant_A_op_een_voormiddag_opleiding_met_A_volgt_de_daghelftgrens(
        int startUur, int startMinuut, int stopUur, int stopMinuut, bool toegestaan)
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.Voormiddag, a.Klant)));

        var resultaat = await _registraties.ToevoegenAsync(new RegistratieInvoer(
            a.Klant, a.Project, Dinsdag, new TimeOnly(startUur, startMinuut), new TimeOnly(stopUur, stopMinuut), "Werk"));

        Assert.Equal(toegestaan, resultaat.Geslaagd);
    }

    [Fact]
    public async Task Opleiding_met_klant_A_op_een_dag_met_registraties_van_A_wordt_geweigerd()
    {
        var a = await KlantMetProjectAsync("Acme", "A", 40m);
        AssertGeslaagd(await _registraties.ToevoegenAsync(
            new RegistratieInvoer(a.Klant, a.Project, Dinsdag, new TimeOnly(9, 0), new TimeOnly(10, 0), "Werk")));

        await AssertGeweigerdAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, a.Klant), "A 09:00–10:00 Werk");
    }

    [Fact]
    public async Task Een_klant_waarnaar_een_opleiding_verwijst_kan_niet_verwijderd_worden()
    {
        var klant = (await _klanten.AanmakenAsync(new KlantInvoer("Acme", "A", "#1f77b4"))).Waarde;
        AssertGeslaagd(await _afwezigheden.ToevoegenAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, klant)));

        var resultaat = await _klanten.VerwijderenAsync(klant);

        Assert.False(resultaat.Geslaagd);
        Assert.Contains("1 afwezigheid", string.Join(" ", resultaat.Fouten));
        Assert.NotNull(await _klanten.OphalenAsync(klant));
    }

    [Fact]
    public async Task Onbestaande_klant_bij_een_opleiding_wordt_geweigerd() =>
        await AssertGeweigerdAsync(Opleiding(Dinsdag, AfwezigheidDeel.HeleDag, 999), "bestaat niet");
}
