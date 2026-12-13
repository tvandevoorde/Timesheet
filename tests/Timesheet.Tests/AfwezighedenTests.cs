using Timesheet.Core.Berekening;
using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

public sealed class AfwezighedenTests : IDisposable
{
    private static readonly DateOnly Maandag = new(2026, 2, 2);
    private static readonly DateOnly Dinsdag = new(2026, 2, 3);
    private static readonly DateOnly Zaterdag = new(2026, 2, 7);

    private readonly TestDatabank _db = new();
    private readonly AfwezigheidDienst _afwezigheden;
    private readonly KlantDienst _klanten;
    private readonly RegistratieDienst _registraties;
    private readonly FeestdagDienst _feestdagen;
    private readonly JaaroverzichtDienst _overzicht;

    public AfwezighedenTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        _afwezigheden = new AfwezigheidDienst(_db, _db.Standaardgebruiker);
        _klanten = new KlantDienst(_db, klok, _db.Standaardgebruiker);
        _registraties = new RegistratieDienst(_db, _db.Standaardgebruiker);
        _feestdagen = new FeestdagDienst(_db, _db.Standaardgebruiker);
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

    private static AfwezigheidInvoer Invoer(AfwezigheidSoort soort, DateOnly van, DateOnly? tot = null) => new(soort, van, tot ?? van);

    private static DagOverzicht Dag(Jaaroverzicht overzicht, DateOnly datum) =>
        overzicht.Maanden[datum.Month - 1].Dagen[datum.Day - 1];

    [Fact]
    public async Task Verlof_op_dinsdag_geeft_geen_te_presteren_uren_voor_alle_klanten_en_het_maandtotaal_daalt()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 40m);
        var beta = await KlantMetProjectAsync("Beta", "BE", 16m);

        var resultaat = await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var overzicht = await _overzicht.BerekenAsync(2026);
        var dag = Dag(overzicht, Dinsdag);
        Assert.Equal(AfwezigheidSoort.Verlof, dag.HeleDagAfwezigheid);
        Assert.Empty(dag.Klanten);
        // Februari 2026 telt 20 werkdagen; met één verlofdag blijven er 19.
        Assert.Equal(
            [(acme.Klant, 19 * 480), (beta.Klant, 19 * 192)],
            overzicht.Maanden[1].Totalen.Select(t => (t.KlantId, t.TePresterenMinuten)));
    }

    [Fact]
    public async Task Periode_van_maandag_tot_zondag_slaat_het_weekend_over()
    {
        var resultaat = await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Maandag.AddDays(6)));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal(5, resultaat.Waarde!.Aangemaakt.Count);
        Assert.Equal([Zaterdag, Zaterdag.AddDays(1)], resultaat.Waarde.Overgeslagen.Select(o => o.Datum));
        Assert.All(resultaat.Waarde.Overgeslagen, o => Assert.True(o.IsWeekend));
        Assert.Equal(5, (await _afwezigheden.VanJaarAsync(2026)).Count);
    }

    [Fact]
    public async Task Periode_over_de_nationale_feestdag_slaat_de_feestdag_over()
    {
        var resultaat = await _afwezigheden.ToevoegenAsync(
            Invoer(AfwezigheidSoort.Verlof, new DateOnly(2026, 7, 20), new DateOnly(2026, 7, 22)));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal([new DateOnly(2026, 7, 20), new DateOnly(2026, 7, 22)], resultaat.Waarde!.Aangemaakt);
        var overgeslagen = Assert.Single(resultaat.Waarde.Overgeslagen);
        Assert.Equal((new DateOnly(2026, 7, 21), "Nationale feestdag"), (overgeslagen.Datum, overgeslagen.FeestdagNaam));
    }

    private async Task AssertGeweigerdAsync(AfwezigheidInvoer invoer, params string[] verwachtInFout)
    {
        var aantalVoor = (await _afwezigheden.VanJaarAsync(invoer.Van.Year)).Count;

        var resultaat = await _afwezigheden.ToevoegenAsync(invoer);

        Assert.False(resultaat.Geslaagd);
        var fouten = string.Join(" ", resultaat.Fouten);
        Assert.All(verwachtInFout, verwacht => Assert.Contains(verwacht, fouten));
        Assert.Equal(aantalVoor, (await _afwezigheden.VanJaarAsync(invoer.Van.Year)).Count);
    }

    [Fact]
    public async Task Losse_dag_op_een_zaterdag_wordt_geweigerd() =>
        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Ziekte, Zaterdag), "07/02/2026", "weekend");

    [Fact]
    public async Task Losse_dag_op_een_feestdag_wordt_geweigerd() =>
        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, new DateOnly(2026, 7, 21)), "21/07/2026", "Nationale feestdag");

    [Fact]
    public async Task Periode_zonder_werkdagen_wordt_geweigerd() =>
        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, Zaterdag, Zaterdag.AddDays(1)), "geen werkdagen");

    [Fact]
    public async Task Soort_is_verplicht() =>
        await AssertGeweigerdAsync(new AfwezigheidInvoer(null, Dinsdag, Dinsdag), "soort");

    [Fact]
    public async Task Tot_voor_van_wordt_geweigerd() =>
        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag, Maandag), "tot");

    [Fact]
    public async Task Tweede_afwezigheid_op_dezelfde_dag_wordt_geweigerd()
    {
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Ziekte, Dinsdag), "03/02/2026", "Verlof");
    }

    [Fact]
    public async Task Periode_met_een_bezette_dag_wordt_volledig_geweigerd()
    {
        var woensdag = Dinsdag.AddDays(1);
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, woensdag));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Maandag.AddDays(4)), "04/02/2026", "Ziekte");

        Assert.Equal([woensdag], (await _afwezigheden.VanJaarAsync(2026)).Select(a => a.Datum));
    }

    [Fact]
    public async Task Afwezigheid_op_een_dag_met_registraties_wordt_geweigerd_met_die_registraties()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 40m);
        await _registraties.ToevoegenAsync(new RegistratieInvoer(
            acme.Klant, acme.Project, Dinsdag, new TimeOnly(9, 0), new TimeOnly(10, 30), "Overleg"));

        await AssertGeweigerdAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Dinsdag.AddDays(1)), "03/02/2026", "AC 09:00–10:30 Overleg");
    }

    [Fact]
    public async Task Registratie_op_een_verlofdag_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 40m);
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag));

        var resultaat = await _registraties.ToevoegenAsync(new RegistratieInvoer(
            acme.Klant, acme.Project, Dinsdag, new TimeOnly(9, 0), new TimeOnly(10, 0), "Toch even"));

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("Verlof"));
        Assert.Empty(await _registraties.VanDagAsync(Dinsdag));
    }

    [Fact]
    public async Task Registratie_verplaatsen_naar_een_verlofdag_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 40m);
        var id = (await _registraties.ToevoegenAsync(new RegistratieInvoer(
            acme.Klant, acme.Project, Maandag, new TimeOnly(9, 0), new TimeOnly(10, 0), "Overleg"))).Waarde;
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, Dinsdag));

        var resultaat = await _registraties.AanpassenAsync(id, new RegistratieInvoer(
            acme.Klant, acme.Project, Dinsdag, new TimeOnly(9, 0), new TimeOnly(10, 0), "Overleg"));

        Assert.False(resultaat.Geslaagd);
        Assert.Single(await _registraties.VanDagAsync(Maandag));
    }

    [Fact]
    public async Task Feestdag_toevoegen_op_een_dag_met_een_afwezigheid_geeft_een_waarschuwing()
    {
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag));

        var resultaat = await _feestdagen.ToevoegenAsync(Dinsdag, "Brugdag");

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Contains(resultaat.Waarschuwingen, w => w.Contains("03/02/2026") && w.Contains("Verlof"));
        Assert.Single(await _afwezigheden.VanJaarAsync(2026));
    }

    [Fact]
    public async Task Aanpassen_wijzigt_soort_en_datum_en_botst_niet_met_zichzelf()
    {
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag));
        var id = Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Id;

        Assert.True((await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Ziekte, Dinsdag, AfwezigheidDeel.HeleDag))).Geslaagd);
        var resultaat = await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Ziekte, Maandag, AfwezigheidDeel.HeleDag));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var afwezigheid = Assert.Single(await _afwezigheden.VanJaarAsync(2026));
        Assert.Equal((Maandag, AfwezigheidSoort.Ziekte), (afwezigheid.Datum, afwezigheid.Soort));
    }

    [Fact]
    public async Task Aanpassen_naar_een_weekend_een_bezette_dag_of_een_dag_met_registraties_wordt_geweigerd()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC", 40m);
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Dinsdag));
        var woensdag = Dinsdag.AddDays(1);
        await _registraties.ToevoegenAsync(new RegistratieInvoer(
            acme.Klant, acme.Project, woensdag, new TimeOnly(9, 0), new TimeOnly(10, 0), "Overleg"));
        var id = (await _afwezigheden.VanJaarAsync(2026)).First().Id;

        Assert.Contains("weekend", string.Join(" ", (await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Verlof, Zaterdag, AfwezigheidDeel.HeleDag))).Fouten));
        Assert.Contains("Verlof", string.Join(" ", (await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.HeleDag))).Fouten));
        Assert.Contains("Overleg", string.Join(" ", (await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Verlof, woensdag, AfwezigheidDeel.HeleDag))).Fouten));
        Assert.Equal([Maandag, Dinsdag], (await _afwezigheden.VanJaarAsync(2026)).Select(a => a.Datum));
    }

    [Fact]
    public async Task Verwijderde_afwezigheid_geeft_de_te_presteren_uren_terug()
    {
        await KlantMetProjectAsync("Acme", "AC", 40m);
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag));
        var id = Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Id;

        var resultaat = await _afwezigheden.VerwijderenAsync(id);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Empty(await _afwezigheden.VanJaarAsync(2026));
        var dag = await _overzicht.DagTotaalAsync(Dinsdag);
        Assert.Null(dag.Dag.HeleDagAfwezigheid);
        Assert.Equal(480, Assert.Single(dag.Dag.Klanten).TePresterenMinuten);
    }

    [Fact]
    public async Task Totaal_per_soort_telt_de_dagen_van_het_jaar()
    {
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Maandag.AddDays(6))); // 5 werkdagen
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, new DateOnly(2026, 3, 10)));
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, new DateOnly(2027, 1, 4))); // ander jaar

        var totalen = await _afwezigheden.TotalenAsync(2026);

        Assert.Equal([(AfwezigheidSoort.Ziekte, 1m), (AfwezigheidSoort.Verlof, 5m)], totalen.Select(t => (t.Soort, t.Dagen)));
    }

    [Fact]
    public async Task Afwezigheid_op_een_latere_feestdag_telt_niet_mee_in_het_totaal_maar_blijft_in_de_lijst()
    {
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Dinsdag));
        await _feestdagen.ToevoegenAsync(Dinsdag, "Brugdag");

        var totalen = await _afwezigheden.TotalenAsync(2026);

        Assert.Equal([(AfwezigheidSoort.Verlof, 1m)], totalen.Select(t => (t.Soort, t.Dagen)));
        Assert.Equal([Maandag, Dinsdag], (await _afwezigheden.VanJaarAsync(2026)).Select(a => a.Datum));
    }

    [Fact]
    public async Task Afwezigheden_van_een_jaar_opvragen_maakt_de_feestdagen_van_dat_jaar_aan()
    {
        await _afwezigheden.VanJaarAsync(2027);

        // 2026 wordt pas hierna aangemaakt: krijgt 2027 de oudste id's, dan maakte het afwezigheidsscherm het jaar aan.
        var feestdagen2026 = await _feestdagen.VanJaarAsync(2026);
        var feestdagen2027 = await _feestdagen.VanJaarAsync(2027);

        Assert.True(feestdagen2027.Max(f => f.Id) < feestdagen2026.Min(f => f.Id),
            "De feestdagen van 2027 hadden al aangemaakt moeten zijn bij het opvragen van de afwezigheden.");
    }

    [Fact]
    public async Task Afwezigheid_op_een_latere_feestdag_blijft_aanpasbaar_zolang_de_datum_niet_wijzigt()
    {
        await _afwezigheden.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag));
        await _feestdagen.ToevoegenAsync(Dinsdag, "Brugdag");
        var id = Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Id;

        var resultaat = await _afwezigheden.AanpassenAsync(id, new AfwezigheidAanpassing(AfwezigheidSoort.Ziekte, Dinsdag, AfwezigheidDeel.HeleDag));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal(AfwezigheidSoort.Ziekte, Assert.Single(await _afwezigheden.VanJaarAsync(2026)).Soort);
    }
}