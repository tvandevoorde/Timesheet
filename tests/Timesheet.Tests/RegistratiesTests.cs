using Timesheet.Core.Diensten;

namespace Timesheet.Tests;

public sealed class RegistratiesTests : IDisposable
{
    private static readonly DateOnly Dinsdag = new(2026, 2, 3);

    private readonly TestDatabank _db = new();
    private readonly KlantDienst _klanten;
    private readonly RegistratieDienst _registraties;
    private readonly JaaroverzichtDienst _overzicht;

    public RegistratiesTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        _klanten = new KlantDienst(_db, klok, _db.Standaardgebruiker);
        _registraties = new RegistratieDienst(_db, _db.Standaardgebruiker);
        _overzicht = new JaaroverzichtDienst(_db, klok, _db.Standaardgebruiker);
    }

    public void Dispose() => _db.Dispose();

    private async Task<(int Klant, int Project)> KlantMetProjectAsync(string naam, string code, decimal weekuren = 40m)
    {
        var klant = (await _klanten.AanmakenAsync(new KlantInvoer(naam, code, "#1f77b4"))).Waarde;
        await _klanten.WeekregelingToevoegenAsync(klant, new DateOnly(2026, 1, 1), weekuren);
        var project = (await _klanten.ProjectToevoegenAsync(klant, "Algemeen")).Waarde;
        return (klant, project);
    }

    private static RegistratieInvoer Invoer((int Klant, int Project) kp, DateOnly datum, string start, string stop, string omschrijving = "Werk") =>
        new(kp.Klant, kp.Project, datum, TimeOnly.Parse(start), TimeOnly.Parse(stop), omschrijving);

    private async Task AssertGeweigerdAsync(RegistratieInvoer invoer, string verwachtInFout)
    {
        var aantalVoor = (await _registraties.VanDagAsync(invoer.Datum)).Count;
        var resultaat = await _registraties.ToevoegenAsync(invoer);
        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains(verwachtInFout, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(aantalVoor, (await _registraties.VanDagAsync(invoer.Datum)).Count);
    }

    [Fact]
    public async Task Overlap_met_dezelfde_klant_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "12:00"));

        await AssertGeweigerdAsync(Invoer(acme, Dinsdag, "11:30", "13:00"), "09:00–12:00");
    }

    [Fact]
    public async Task Overlap_met_een_andere_klant_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var beta = await KlantMetProjectAsync("Beta", "BE");
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "12:00"));

        await AssertGeweigerdAsync(Invoer(beta, Dinsdag, "08:00", "17:00"), "overlapt");
    }

    [Fact]
    public async Task Aansluitende_registraties_mogen()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "10:00", "12:00"));

        var resultaat = await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "12:00", "13:00"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal(2, (await _registraties.VanDagAsync(Dinsdag)).Count);
    }

    [Fact]
    public async Task Registratie_op_een_andere_dag_overlapt_niet()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "12:00"));

        var resultaat = await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag.AddDays(1), "09:00", "12:00"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
    }

    [Theory]
    [InlineData("12:00", "09:00")]
    [InlineData("09:00", "09:00")]
    public async Task Stop_moet_na_start_liggen(string start, string stop)
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");

        await AssertGeweigerdAsync(Invoer(acme, Dinsdag, start, stop), "na het startuur");
    }

    [Theory]
    [InlineData("09:03", "10:00")]
    [InlineData("09:00", "10:02")]
    public async Task Tijden_moeten_een_veelvoud_van_vijf_minuten_zijn(string start, string stop)
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");

        await AssertGeweigerdAsync(Invoer(acme, Dinsdag, start, stop), "5 minuten");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Omschrijving_is_verplicht(string omschrijving)
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");

        await AssertGeweigerdAsync(Invoer(acme, Dinsdag, "09:00", "10:00", omschrijving), "omschrijving");
    }

    [Fact]
    public async Task Ontbrekende_velden_worden_allemaal_gemeld()
    {
        var resultaat = await _registraties.ToevoegenAsync(new RegistratieInvoer(null, null, Dinsdag, null, null, null));

        Assert.False(resultaat.Geslaagd);
        foreach (var veld in new[] { "klant", "project", "startuur", "stopuur", "omschrijving" })
            Assert.Contains(resultaat.Fouten, f => f.Contains(veld, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Project_van_een_andere_klant_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var beta = await KlantMetProjectAsync("Beta", "BE");

        await AssertGeweigerdAsync(Invoer((acme.Klant, beta.Project), Dinsdag, "09:00", "10:00"), "hoort niet bij");
    }

    [Fact]
    public async Task Nieuwe_registratie_op_gearchiveerd_project_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        await _klanten.ProjectArchiverenAsync(acme.Project, gearchiveerd: true);

        await AssertGeweigerdAsync(Invoer(acme, Dinsdag, "09:00", "10:00"), "gearchiveerd");
    }

    [Fact]
    public async Task Nieuwe_registratie_bij_gearchiveerde_klant_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        await _klanten.ArchiverenAsync(acme.Klant, gearchiveerd: true);

        await AssertGeweigerdAsync(Invoer(acme, Dinsdag, "09:00", "10:00"), "gearchiveerd");
    }

    [Fact]
    public async Task Bestaande_registratie_op_gearchiveerd_project_blijft_aanpasbaar()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var id = (await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "10:00"))).Waarde;
        await _klanten.ProjectArchiverenAsync(acme.Project, gearchiveerd: true);

        var resultaat = await _registraties.AanpassenAsync(id, Invoer(acme, Dinsdag, "09:00", "11:00", "Langer"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var registratie = Assert.Single(await _registraties.VanDagAsync(Dinsdag));
        Assert.Equal(("Langer", 120), (registratie.Omschrijving, registratie.DuurMinuten));
    }

    [Fact]
    public async Task Aanpassen_botst_niet_met_zichzelf_maar_wel_met_andere()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var eerste = (await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "10:00"))).Waarde;
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "13:00", "14:00"));

        Assert.True((await _registraties.AanpassenAsync(eerste, Invoer(acme, Dinsdag, "09:00", "12:00"))).Geslaagd);
        Assert.False((await _registraties.AanpassenAsync(eerste, Invoer(acme, Dinsdag, "09:00", "13:30"))).Geslaagd);
    }

    [Fact]
    public async Task Verwijderde_registratie_verdwijnt_en_telt_niet_meer_mee()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var id = (await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "10:00"))).Waarde;

        var resultaat = await _registraties.VerwijderenAsync(id);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Empty(await _registraties.VanDagAsync(Dinsdag));
        var dag = Assert.Single((await _overzicht.DagTotaalAsync(Dinsdag)).Dag.Klanten);
        Assert.Equal(0, dag.GepresteerdeMinuten);
    }

    [Fact]
    public async Task Registraties_van_een_dag_staan_gesorteerd_op_startuur()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var beta = await KlantMetProjectAsync("Beta", "BE");
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "13:00", "14:00"));
        await _registraties.ToevoegenAsync(Invoer(beta, Dinsdag, "08:00", "09:00"));
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "10:00", "11:00"));

        var registraties = await _registraties.VanDagAsync(Dinsdag);

        Assert.Equal(["08:00", "10:00", "13:00"], registraties.Select(r => r.Start.ToString("HH:mm")));
    }

    [Fact]
    public async Task Uren_op_zaterdag_zijn_zichtbaar_en_tellen_mee_in_het_maandtotaal()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var zaterdag = new DateOnly(2026, 2, 7);

        await _registraties.ToevoegenAsync(Invoer(acme, zaterdag, "09:00", "12:00"));

        var overzicht = await _overzicht.BerekenAsync(2026);
        var dag = Assert.Single(overzicht.Maanden[1].Dagen[6].Klanten);
        Assert.Equal((180, 0), (dag.GepresteerdeMinuten, dag.TePresterenMinuten));
        var totaal = Assert.Single(overzicht.Maanden[1].Totalen);
        Assert.Equal((180, 20 * 480), (totaal.GepresteerdeMinuten, totaal.TePresterenMinuten));
    }

    [Fact]
    public async Task Klant_zonder_regeling_met_uren_verschijnt_toch()
    {
        var klant = (await _klanten.AanmakenAsync(new KlantInvoer("Gamma", "GA", "#1f77b4"))).Waarde;
        var project = (await _klanten.ProjectToevoegenAsync(klant, "Ad hoc")).Waarde;

        await _registraties.ToevoegenAsync(Invoer((klant, project), Dinsdag, "14:00", "15:30"));

        var dag = Assert.Single((await _overzicht.DagTotaalAsync(Dinsdag)).Dag.Klanten);
        Assert.Equal((klant, 90, 0), (dag.KlantId, dag.GepresteerdeMinuten, dag.TePresterenMinuten));
    }

    [Fact]
    public async Task Project_met_registraties_verwijderen_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "10:00"));

        var resultaat = await _klanten.ProjectVerwijderenAsync(acme.Project);

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("registratie", StringComparison.OrdinalIgnoreCase));
        Assert.Single(await _klanten.ProjectenAsync(acme.Klant));
    }

    [Fact]
    public async Task Klant_met_registraties_verwijderen_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "10:00"));

        var resultaat = await _klanten.VerwijderenAsync(acme.Klant);

        Assert.False(resultaat.Geslaagd);
        Assert.NotNull(await _klanten.OphalenAsync(acme.Klant));
        Assert.Single(await _registraties.VanDagAsync(Dinsdag));
    }

    [Fact]
    public async Task Kiesbaar_zijn_enkel_actieve_klanten_en_projecten()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var beta = await KlantMetProjectAsync("Beta", "BE");
        var oud = (await _klanten.ProjectToevoegenAsync(acme.Klant, "Oud")).Waarde;
        await _klanten.ProjectArchiverenAsync(oud, gearchiveerd: true);
        await _klanten.ArchiverenAsync(beta.Klant, gearchiveerd: true);

        Assert.Equal(["AC"], (await _registraties.KiesbareKlantenAsync()).Select(k => k.Code));
        Assert.Equal(["Algemeen"], (await _registraties.KiesbareProjectenAsync(acme.Klant)).Select(p => p.Naam));
    }

    [Fact]
    public async Task Bij_aanpassen_blijven_gearchiveerde_klant_en_project_van_de_registratie_kiesbaar()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var beta = await KlantMetProjectAsync("Beta", "BE");
        var id = (await _registraties.ToevoegenAsync(Invoer(beta, Dinsdag, "09:00", "10:00"))).Waarde;
        await _klanten.ProjectArchiverenAsync(beta.Project, gearchiveerd: true);
        await _klanten.ArchiverenAsync(beta.Klant, gearchiveerd: true);

        Assert.Equal(["AC", "BE"], (await _registraties.KiesbareKlantenAsync(id)).Select(k => k.Code));
        Assert.Equal(["Algemeen"], (await _registraties.KiesbareProjectenAsync(beta.Klant, id)).Select(p => p.Naam));
        Assert.Empty(await _registraties.KiesbareProjectenAsync(beta.Klant));
        Assert.Equal(["Algemeen"], (await _registraties.KiesbareProjectenAsync(acme.Klant, id)).Select(p => p.Naam));
    }

    [Fact]
    public async Task Dagtotaal_geeft_per_klant_gepresteerd_en_te_presteren()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 40m);
        var beta = await KlantMetProjectAsync("Beta", "BE", 16m);
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "12:00"));
        await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "13:00", "15:30"));

        var dag = await _overzicht.DagTotaalAsync(Dinsdag);

        Assert.Equal(Dinsdag, dag.Dag.Datum);
        Assert.Equal(
            [("AC", 330, 480), ("BE", 0, 192)],
            dag.Dag.Klanten.Select(k => (dag.Klanten[k.KlantId].Code, k.GepresteerdeMinuten, k.TePresterenMinuten)));
    }

    [Fact]
    public async Task Registratie_staat_in_de_lijst_van_de_dag_en_telt_als_gepresteerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");

        var resultaat = await _registraties.ToevoegenAsync(Invoer(acme, Dinsdag, "09:00", "12:30", "Analyse"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var registratie = Assert.Single(await _registraties.VanDagAsync(Dinsdag));
        Assert.Equal((acme.Klant, "AC", "Algemeen", "Analyse", 210),
            (registratie.KlantId, registratie.KlantCode, registratie.ProjectNaam, registratie.Omschrijving, registratie.DuurMinuten));

        var overzicht = await _overzicht.BerekenAsync(2026);
        var dag = Assert.Single(overzicht.Maanden[1].Dagen[2].Klanten);
        Assert.Equal((210, 480), (dag.GepresteerdeMinuten, dag.TePresterenMinuten));
    }
}
