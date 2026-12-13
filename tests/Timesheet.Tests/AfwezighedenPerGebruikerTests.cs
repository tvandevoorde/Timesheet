using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

/// <summary>Afwezigheden zijn per <b>Gebruiker</b> gescheiden: lijst, totalen, bezette dagen en conflicterende registraties.</summary>
public sealed class AfwezighedenPerGebruikerTests : IDisposable
{
    private static readonly DateOnly Maandag = new(2026, 2, 9);
    private static readonly DateOnly Dinsdag = new(2026, 2, 10);
    private static readonly DateOnly Woensdag = new(2026, 2, 11);
    private static readonly DateOnly Vrijdag = new(2026, 2, 13);
    private static readonly DateOnly VolgendeDinsdag = new(2026, 2, 17);

    private readonly TestDatabank _db = new();
    private readonly VasteKlok _klok = VasteKlok.Op(2026, 2, 10);
    private readonly VasteGebruiker _a;
    private readonly VasteGebruiker _b;
    private readonly AfwezigheidDienst _afwezighedenA;
    private readonly AfwezigheidDienst _afwezighedenB;

    public AfwezighedenPerGebruikerTests()
    {
        _a = VasteGebruiker.In(_db, "a@voorbeeld.be");
        _b = VasteGebruiker.In(_db, "b@voorbeeld.be");
        _afwezighedenA = new AfwezigheidDienst(_db, _a);
        _afwezighedenB = new AfwezigheidDienst(_db, _b);
    }

    public void Dispose() => _db.Dispose();

    private static AfwezigheidInvoer Invoer(AfwezigheidSoort soort, DateOnly van, DateOnly? tot = null) => new(soort, van, tot ?? van);

    private static async Task GeslaagdAsync(Task<Resultaat<AfwezigheidToevoeging>> toevoeging)
    {
        var resultaat = await toevoeging;
        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
    }

    [Fact]
    public async Task B_ziet_de_afwezigheden_en_totalen_van_A_niet()
    {
        await GeslaagdAsync(_afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Vrijdag)));
        await GeslaagdAsync(_afwezighedenB.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, VolgendeDinsdag)));

        Assert.Equal([(VolgendeDinsdag, AfwezigheidSoort.Ziekte)], (await _afwezighedenB.VanJaarAsync(2026)).Select(a => (a.Datum, a.Soort)));
        Assert.Equal([new AfwezigheidTotaal(AfwezigheidSoort.Ziekte, 1m)], await _afwezighedenB.TotalenAsync(2026));
        Assert.Equal([new AfwezigheidTotaal(AfwezigheidSoort.Verlof, 5m)], await _afwezighedenA.TotalenAsync(2026));
    }

    [Fact]
    public async Task Verlof_van_A_blokkeert_het_verlof_van_B_op_dezelfde_dagen_niet()
    {
        await GeslaagdAsync(_afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Vrijdag)));

        await GeslaagdAsync(_afwezighedenB.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag)));
        await GeslaagdAsync(_afwezighedenB.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, Woensdag, Vrijdag)));

        Assert.Equal(
            [AfwezigheidSoort.Verlof, AfwezigheidSoort.Ziekte, AfwezigheidSoort.Ziekte, AfwezigheidSoort.Ziekte],
            (await _afwezighedenB.VanJaarAsync(2026)).Select(a => a.Soort));
        Assert.Equal(5, (await _afwezighedenA.VanJaarAsync(2026)).Count);
    }

    private static async Task<RegistratieInvoer> RegistratieAsync(KlantDienst klanten, DateOnly datum)
    {
        var klant = (await klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;
        var project = (await klanten.ProjectToevoegenAsync(klant, "Website")).Waarde;
        return new RegistratieInvoer(klant, project, datum, new TimeOnly(9, 0), new TimeOnly(12, 0), "Overleg");
    }

    [Fact]
    public async Task Registraties_van_A_blokkeren_de_afwezigheid_van_B_niet()
    {
        var registratieA = await RegistratieAsync(new KlantDienst(_db, _klok, _a), Dinsdag);
        var toevoeging = await new RegistratieDienst(_db, _a).ToevoegenAsync(registratieA);
        Assert.True(toevoeging.Geslaagd, string.Join("; ", toevoeging.Fouten));

        await GeslaagdAsync(_afwezighedenB.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Vrijdag)));

        var vanA = await _afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag));
        Assert.False(vanA.Geslaagd);
        Assert.Contains(vanA.Fouten, f => f.StartsWith("Op deze dag(en) staan registraties", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Verlof_van_A_blokkeert_de_registratie_van_B_niet()
    {
        await GeslaagdAsync(_afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag)));

        var resultaat = await new RegistratieDienst(_db, _b).ToevoegenAsync(await RegistratieAsync(new KlantDienst(_db, _klok, _b), Dinsdag));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
    }

    [Fact]
    public async Task Een_nieuwe_feestdag_van_B_waarschuwt_niet_voor_de_afwezigheden_en_registraties_van_A()
    {
        var registratieA = await RegistratieAsync(new KlantDienst(_db, _klok, _a), Dinsdag);
        Assert.True((await new RegistratieDienst(_db, _a).ToevoegenAsync(registratieA with { Start = new TimeOnly(13, 0), Stop = new TimeOnly(17, 0) })).Geslaagd);
        await GeslaagdAsync(_afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag) with { Deel = AfwezigheidDeel.Voormiddag }));

        var feestdagenB = new FeestdagDienst(_db, _b);

        var vanB = await feestdagenB.ToevoegenAsync(Dinsdag, "Brugdag");
        await feestdagenB.VerwijderenAsync(vanB.Waarde);
        var verplaatstB = await feestdagenB.AanpassenAsync((await feestdagenB.ToevoegenAsync(Woensdag, "Brugdag")).Waarde, Dinsdag, "Brugdag");
        var vanA = await new FeestdagDienst(_db, _a).ToevoegenAsync(Dinsdag, "Brugdag");

        Assert.True(vanB.Geslaagd, string.Join("; ", vanB.Fouten));
        Assert.Empty(vanB.Waarschuwingen);
        Assert.True(verplaatstB.Geslaagd, string.Join("; ", verplaatstB.Fouten));
        Assert.Empty(verplaatstB.Waarschuwingen);
        Assert.Equal(2, vanA.Waarschuwingen.Count);
    }

    [Fact]
    public async Task B_kan_de_afwezigheid_van_A_niet_aanpassen_of_verwijderen()
    {
        await GeslaagdAsync(_afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag)));
        var vanA = Assert.Single(await _afwezighedenA.VanJaarAsync(2026)).Id;
        var aanpassing = new AfwezigheidAanpassing(AfwezigheidSoort.Ziekte, Woensdag, AfwezigheidDeel.Voormiddag);

        foreach (var actie in new Func<int, Task<Resultaat>>[] { id => _afwezighedenB.AanpassenAsync(id, aanpassing), _afwezighedenB.VerwijderenAsync })
        {
            var onbestaand = await actie(999);
            var resultaat = await actie(vanA);
            Assert.False(resultaat.Geslaagd);
            Assert.Equal(onbestaand.Fouten, resultaat.Fouten);
        }

        Assert.Equal([(Dinsdag, AfwezigheidSoort.Verlof, AfwezigheidDeel.HeleDag)],
            (await _afwezighedenA.VanJaarAsync(2026)).Select(a => (a.Datum, a.Soort, a.Deel)));
    }

    [Fact]
    public async Task B_kan_geen_opleiding_toevoegen_of_aanpassen_naar_de_klant_van_A()
    {
        var acme = (await new KlantDienst(_db, _klok, _a).AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;
        await GeslaagdAsync(_afwezighedenB.ToevoegenAsync(Invoer(AfwezigheidSoort.Opleiding, Maandag)));
        var opleidingB = Assert.Single(await _afwezighedenB.VanJaarAsync(2026)).Id;

        var toegevoegd = await _afwezighedenB.ToevoegenAsync(Invoer(AfwezigheidSoort.Opleiding, Dinsdag) with { KlantId = acme });
        var aangepast = await _afwezighedenB.AanpassenAsync(opleidingB, new AfwezigheidAanpassing(AfwezigheidSoort.Opleiding, Maandag, AfwezigheidDeel.HeleDag, acme));

        Assert.Equal(["Deze klant bestaat niet (meer)."], toegevoegd.Fouten);
        Assert.Equal(["Deze klant bestaat niet (meer)."], aangepast.Fouten);
        Assert.Null(Assert.Single(await _afwezighedenB.VanJaarAsync(2026)).KlantId);
    }

    [Fact]
    public async Task Met_het_id_van_een_opleiding_van_A_krijgt_B_alleen_zijn_eigen_actieve_klanten_te_kiezen()
    {
        var klantenA = new KlantDienst(_db, _klok, _a);
        var acme = (await klantenA.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;
        await GeslaagdAsync(_afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Opleiding, Dinsdag) with { KlantId = acme }));
        Assert.True((await klantenA.ArchiverenAsync(acme, true)).Geslaagd);
        var opleidingA = Assert.Single(await _afwezighedenA.VanJaarAsync(2026)).Id;
        var beta = (await new KlantDienst(_db, _klok, _b).AanmakenAsync(new KlantInvoer("Beta", "BE", "#ff7f0e"))).Waarde;

        Assert.Equal([acme], (await _afwezighedenA.KiesbareKlantenAsync(opleidingA)).Select(k => k.Id));
        Assert.Equal([beta], (await _afwezighedenB.KiesbareKlantenAsync(opleidingA)).Select(k => k.Id));
    }

    [Fact]
    public async Task B_kan_zijn_afwezigheid_verplaatsen_naar_een_dag_waarop_A_afwezig_is()
    {
        await GeslaagdAsync(_afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Dinsdag)));
        await GeslaagdAsync(_afwezighedenB.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag)));
        var vanB = Assert.Single(await _afwezighedenB.VanJaarAsync(2026)).Id;

        var resultaat = await _afwezighedenB.AanpassenAsync(vanB, new AfwezigheidAanpassing(AfwezigheidSoort.Verlof, Dinsdag, AfwezigheidDeel.HeleDag));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal(Dinsdag, Assert.Single(await _afwezighedenB.VanJaarAsync(2026)).Datum);
    }
}
