using Timesheet.Core.Berekening;
using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

/// <summary>In een dagcel van het jaaroverzicht staat een klant alleen als er die dag iets voor geboekt is.</summary>
public sealed class GeboekteKlantenTests : IDisposable
{
    private static readonly DateOnly Dinsdag = new(2026, 2, 3);
    private static readonly DateOnly Woensdag = new(2026, 2, 4);

    private readonly TestDatabank _db = new();
    private readonly KlantDienst _klanten;
    private readonly RegistratieDienst _registraties;
    private readonly AfwezigheidDienst _afwezigheden;
    private readonly JaaroverzichtDienst _overzicht;

    public GeboekteKlantenTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        _klanten = new KlantDienst(_db, klok, _db.Standaardgebruiker);
        _registraties = new RegistratieDienst(_db, _db.Standaardgebruiker);
        _afwezigheden = new AfwezigheidDienst(_db, _db.Standaardgebruiker);
        _overzicht = new JaaroverzichtDienst(_db, klok, _db.Standaardgebruiker);
    }

    public void Dispose() => _db.Dispose();

    private async Task<(int Klant, int Project)> KlantMetProjectAsync(string naam, string code)
    {
        var klant = (await _klanten.AanmakenAsync(new KlantInvoer(naam, code, "#1f77b4"))).Waarde;
        await _klanten.WeekregelingToevoegenAsync(klant, new DateOnly(2026, 1, 1), 40m);
        var project = (await _klanten.ProjectToevoegenAsync(klant, "Algemeen")).Waarde;
        return (klant, project);
    }

    private async Task<DagOverzicht> DagAsync(DateOnly datum) =>
        (await _overzicht.BerekenAsync(datum.Year)).Maanden[datum.Month - 1].Dagen[datum.Day - 1];

    [Fact]
    public async Task Een_klant_met_registraties_staat_in_de_dagcel_een_klant_zonder_niet()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var beta = await KlantMetProjectAsync("Beta", "BE");
        var registratie = await _registraties.ToevoegenAsync(new RegistratieInvoer(
            acme.Klant, acme.Project, Dinsdag, new TimeOnly(9, 0), new TimeOnly(12, 0), "Werk"));
        Assert.True(registratie.Geslaagd, string.Join("; ", registratie.Fouten));

        var dinsdag = await DagAsync(Dinsdag);

        var geboekt = Assert.Single(dinsdag.GeboekteKlanten);
        Assert.Equal((acme.Klant, 180, 480), (geboekt.KlantId, geboekt.GepresteerdeMinuten, geboekt.TePresterenMinuten));
        Assert.Contains(dinsdag.Klanten, k => k.KlantId == beta.Klant && k.TePresterenMinuten == 480); // telt wel mee in het maandtotaal
    }

    [Fact]
    public async Task Zonder_boekingen_blijft_de_dagcel_leeg_maar_het_maandtotaal_toont_de_te_presteren_uren()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");

        var overzicht = await _overzicht.BerekenAsync(2026);

        Assert.Empty(overzicht.Maanden[1].Dagen[Woensdag.Day - 1].GeboekteKlanten);
        var totaal = Assert.Single(overzicht.Maanden[1].Totalen);
        Assert.Equal((acme.Klant, 0, 480 * 20), (totaal.KlantId, totaal.GepresteerdeMinuten, totaal.TePresterenMinuten));
    }

    [Fact]
    public async Task Een_opleiding_met_de_klant_telt_als_boeking()
    {
        var acme = await KlantMetProjectAsync("Acme", "AC");
        var opleiding = await _afwezigheden.ToevoegenAsync(new AfwezigheidInvoer(
            AfwezigheidSoort.Opleiding, Dinsdag, Dinsdag, AfwezigheidDeel.HeleDag, acme.Klant));
        Assert.True(opleiding.Geslaagd, string.Join("; ", opleiding.Fouten));

        var geboekt = Assert.Single((await DagAsync(Dinsdag)).GeboekteKlanten);

        Assert.Equal((acme.Klant, 480, 480), (geboekt.KlantId, geboekt.GepresteerdeMinuten, geboekt.TePresterenMinuten));
    }
}
