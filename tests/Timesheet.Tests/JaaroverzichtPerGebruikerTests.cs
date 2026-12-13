using Timesheet.Core.Berekening;
using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

/// <summary>Het jaaroverzicht en de maandtotalen tonen alleen de gegevens van de huidige <b>Gebruiker</b>.</summary>
public sealed class JaaroverzichtPerGebruikerTests : IDisposable
{
    private static readonly DateOnly Dinsdag = new(2026, 2, 3);
    private static readonly DateOnly Woensdag = new(2026, 2, 4);
    private static readonly DateOnly Donderdag = new(2026, 2, 5);
    private static readonly DateOnly Vrijdag = new(2026, 2, 6);

    private readonly TestDatabank _db = new();
    private readonly VasteKlok _klok = VasteKlok.Op(2026, 2, 10);
    private readonly VasteGebruiker _a;
    private readonly VasteGebruiker _b;

    public JaaroverzichtPerGebruikerTests()
    {
        _a = VasteGebruiker.In(_db, "a@voorbeeld.be");
        _b = VasteGebruiker.In(_db, "b@voorbeeld.be");
    }

    public void Dispose() => _db.Dispose();

    private static T Geslaagd<T>(Resultaat<T> resultaat)
    {
        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        return resultaat.Waarde!;
    }

    /// <summary>A heeft een klant met weekregeling, uren, verlof, een opleiding met die klant en een brugdag in februari 2026.</summary>
    private async Task GegevensVanAAsync()
    {
        var klanten = new KlantDienst(_db, _klok, _a);
        var acme = Geslaagd(await klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4")));
        Geslaagd(await klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m));
        var project = Geslaagd(await klanten.ProjectToevoegenAsync(acme, "Website"));
        Geslaagd(await new RegistratieDienst(_db, _a).ToevoegenAsync(
            new RegistratieInvoer(acme, project, Dinsdag, new TimeOnly(9, 0), new TimeOnly(12, 0), "Overleg")));
        var afwezigheden = new AfwezigheidDienst(_db, _a);
        Geslaagd(await afwezigheden.ToevoegenAsync(new AfwezigheidInvoer(AfwezigheidSoort.Verlof, Woensdag, Woensdag)));
        Geslaagd(await afwezigheden.ToevoegenAsync(new AfwezigheidInvoer(AfwezigheidSoort.Opleiding, Donderdag, Donderdag, KlantId: acme)));
        Geslaagd(await new FeestdagDienst(_db, _a).ToevoegenAsync(Vrijdag, "Brugdag"));
    }

    private static DagOverzicht Dag(Jaaroverzicht overzicht, DateOnly datum) =>
        overzicht.Maanden[datum.Month - 1].Dagen[datum.Day - 1];

    [Fact]
    public async Task Het_jaaroverzicht_van_B_bevat_geen_klanten_uren_afwezigheden_of_brugdagen_van_A()
    {
        await GegevensVanAAsync();
        var klantenB = new KlantDienst(_db, _klok, _b);
        var beta = Geslaagd(await klantenB.AanmakenAsync(new KlantInvoer("Beta", "BE", "#ff7f0e")));
        Geslaagd(await klantenB.WeekregelingToevoegenAsync(beta, new DateOnly(2026, 1, 1), 40m));

        var overzicht = await new JaaroverzichtDienst(_db, _klok, _b).BerekenAsync(2026);

        Assert.Equal([beta], overzicht.Klanten.Keys);
        foreach (var datum in new[] { Dinsdag, Woensdag, Donderdag, Vrijdag })
        {
            var dag = Dag(overzicht, datum);
            Assert.Null(dag.FeestdagNaam);
            Assert.Empty(dag.Afwezigheden);
            Assert.Equal([new KlantDag(beta, 0, 480)], dag.Klanten);
        }
        // Februari 2026 telt 20 werkdagen en geen wettelijke feestdag: 20 × 8 uur, niets gepresteerd.
        Assert.Equal([new KlantTotaal(beta, 0, 9600)], overzicht.Maanden[1].Totalen);
    }

    [Fact]
    public async Task Het_jaaroverzicht_van_een_nieuwe_gebruiker_is_leeg_ook_als_A_gegevens_heeft()
    {
        await GegevensVanAAsync();

        var overzicht = await new JaaroverzichtDienst(_db, _klok, _b).BerekenAsync(2026);

        Assert.False(overzicht.HeeftKlanten);
        Assert.Empty(overzicht.Klanten);
        Assert.All(overzicht.Maanden, maand =>
        {
            Assert.Empty(maand.Totalen);
            Assert.All(maand.Dagen, dag => Assert.Empty(dag.Klanten));
            Assert.All(maand.Dagen, dag => Assert.Empty(dag.Afwezigheden));
        });
        Assert.Null(Dag(overzicht, Vrijdag).FeestdagNaam);
        Assert.Equal("Nieuwjaar", Dag(overzicht, new DateOnly(2026, 1, 1)).FeestdagNaam);
    }

    [Fact]
    public async Task Het_jaaroverzicht_van_A_toont_zijn_eigen_gegevens()
    {
        await GegevensVanAAsync();

        var overzicht = await new JaaroverzichtDienst(_db, _klok, _a).BerekenAsync(2026);

        var acme = Assert.Single(overzicht.Klanten.Keys);
        Assert.Equal(180, Assert.Single(Dag(overzicht, Dinsdag).Klanten).GepresteerdeMinuten);
        Assert.Equal(AfwezigheidSoort.Verlof, Dag(overzicht, Woensdag).HeleDagAfwezigheid);
        Assert.Equal(new DagAfwezigheid(AfwezigheidSoort.Opleiding, AfwezigheidDeel.HeleDag, acme), Assert.Single(Dag(overzicht, Donderdag).Afwezigheden));
        Assert.Equal("Brugdag", Dag(overzicht, Vrijdag).FeestdagNaam);
    }
}
