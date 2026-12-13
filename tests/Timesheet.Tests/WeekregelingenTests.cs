using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

public sealed class WeekregelingenTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly KlantDienst _klanten;

    public WeekregelingenTests() => _klanten = new KlantDienst(_db, VasteKlok.Op(2026, 3, 15), _db.Standaardgebruiker);

    public void Dispose() => _db.Dispose();

    private async Task<int> KlantAsync() =>
        (await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;

    [Fact]
    public async Task Weekregelingen_staan_gesorteerd_op_datum_met_hun_dagwaarde()
    {
        var acme = await KlantAsync();
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 3, 1), 32m);
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 37.5m);

        var regelingen = await _klanten.WeekregelingenAsync(acme);

        Assert.Equal(
            [(new DateOnly(2026, 1, 1), 2250, 450), (new DateOnly(2026, 3, 1), 1920, 384)],
            regelingen.Select(r => (r.GeldigVanaf, r.WeekMinuten, r.DagMinuten)));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("168.5")]
    public async Task Ongeldige_weekuren_worden_geweigerd(string weekuren)
    {
        var acme = await KlantAsync();

        var resultaat = await _klanten.WeekregelingToevoegenAsync(
            acme, new DateOnly(2026, 1, 1), decimal.Parse(weekuren, System.Globalization.CultureInfo.InvariantCulture));

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("weekuren", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(await _klanten.WeekregelingenAsync(acme));
    }

    [Fact]
    public async Task Nul_uur_is_toegestaan_om_te_stoppen_bij_een_klant()
    {
        var acme = await KlantAsync();

        var resultaat = await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 6, 1), 0m);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
    }

    [Fact]
    public async Task Tweede_regeling_op_dezelfde_datum_wordt_geweigerd()
    {
        var acme = await KlantAsync();
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m);

        var resultaat = await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 32m);

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("01/01/2026"));
        Assert.Single(await _klanten.WeekregelingenAsync(acme));
    }

    [Fact]
    public async Task Regeling_bij_onbestaande_klant_wordt_geweigerd()
    {
        var resultaat = await _klanten.WeekregelingToevoegenAsync(999, new DateOnly(2026, 1, 1), 40m);

        Assert.False(resultaat.Geslaagd);
    }

    [Fact]
    public async Task Aangepaste_regeling_toont_de_nieuwe_waarden()
    {
        var acme = await KlantAsync();
        var id = (await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m)).Waarde;

        var resultaat = await _klanten.WeekregelingAanpassenAsync(id, new DateOnly(2026, 1, 5), 38m, Werkdagen.MaandagTotVrijdag);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var regeling = Assert.Single(await _klanten.WeekregelingenAsync(acme));
        Assert.Equal((new DateOnly(2026, 1, 5), 2280), (regeling.GeldigVanaf, regeling.WeekMinuten));
    }

    [Fact]
    public async Task Aanpassen_naar_de_datum_van_een_andere_regeling_wordt_geweigerd()
    {
        var acme = await KlantAsync();
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m);
        var id = (await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 3, 1), 32m)).Waarde;

        var resultaat = await _klanten.WeekregelingAanpassenAsync(id, new DateOnly(2026, 1, 1), 32m, Werkdagen.MaandagTotVrijdag);

        Assert.False(resultaat.Geslaagd);
    }

    [Fact]
    public async Task Verwijderde_regeling_verdwijnt()
    {
        var acme = await KlantAsync();
        var id = (await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m)).Waarde;

        var resultaat = await _klanten.WeekregelingVerwijderenAsync(id);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Empty(await _klanten.WeekregelingenAsync(acme));
    }

    [Fact]
    public async Task Klant_met_weekregelingen_verwijderen_wordt_geweigerd()
    {
        var acme = await KlantAsync();
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m);

        var resultaat = await _klanten.VerwijderenAsync(acme);

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("weekregeling", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Een_regeling_zonder_gekozen_werkdagen_geldt_van_maandag_tot_vrijdag()
    {
        var acme = await KlantAsync();
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m);

        var regeling = Assert.Single(await _klanten.WeekregelingenAsync(acme));

        Assert.Equal(Werkdagen.MaandagTotVrijdag, regeling.Werkdagen);
        Assert.Equal(480, regeling.DagMinuten);
    }

    [Fact]
    public async Task De_dagwaarde_is_de_weekuren_gedeeld_door_het_aantal_gekozen_werkdagen()
    {
        var acme = await KlantAsync();
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 24m,
            Werkdagen.Maandag | Werkdagen.Dinsdag | Werkdagen.Donderdag);

        var regeling = Assert.Single(await _klanten.WeekregelingenAsync(acme));

        Assert.Equal(Werkdagen.Maandag | Werkdagen.Dinsdag | Werkdagen.Donderdag, regeling.Werkdagen);
        Assert.Equal(480, regeling.DagMinuten); // 24 u / 3 dagen = 8:00
    }

    [Fact]
    public async Task Een_regeling_zonder_werkdagen_wordt_geweigerd()
    {
        var acme = await KlantAsync();

        var resultaat = await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m, Werkdagen.Geen);

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("werkdag", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(await _klanten.WeekregelingenAsync(acme));
    }

    [Fact]
    public async Task Aanpassen_wijzigt_ook_de_werkdagen()
    {
        var acme = await KlantAsync();
        var id = (await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m)).Waarde;

        var resultaat = await _klanten.WeekregelingAanpassenAsync(id, new DateOnly(2026, 1, 1), 16m, Werkdagen.Zaterdag | Werkdagen.Zondag);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var regeling = Assert.Single(await _klanten.WeekregelingenAsync(acme));
        Assert.Equal((Werkdagen.Zaterdag | Werkdagen.Zondag, 480), (regeling.Werkdagen, regeling.DagMinuten));
    }

    [Fact]
    public async Task Klantenlijst_toont_de_weekuren_die_vandaag_gelden()
    {
        var acme = await KlantAsync(); // vandaag = 15/03/2026
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m);
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 3, 1), 32m);
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 6, 1), 0m);
        var beta = (await _klanten.AanmakenAsync(new KlantInvoer("Beta", "BE", "#ff7f0e"))).Waarde;

        var lijst = await _klanten.LijstAsync();

        Assert.Equal(1920, lijst.Single(k => k.Id == acme).HuidigeWeekMinuten);
        Assert.Null(lijst.Single(k => k.Id == beta).HuidigeWeekMinuten);
    }
}
