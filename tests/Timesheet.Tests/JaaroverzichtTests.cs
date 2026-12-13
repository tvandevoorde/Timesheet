using Timesheet.Core.Berekening;
using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

public sealed class JaaroverzichtTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly KlantDienst _klanten;
    private readonly JaaroverzichtDienst _overzicht;

    public JaaroverzichtTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        _klanten = new KlantDienst(_db, klok, _db.Standaardgebruiker);
        _overzicht = new JaaroverzichtDienst(_db, klok, _db.Standaardgebruiker);
    }

    public void Dispose() => _db.Dispose();

    private async Task<int> KlantMetRegelingAsync(string naam, string code, decimal weekuren, DateOnly vanaf)
    {
        var klant = (await _klanten.AanmakenAsync(new KlantInvoer(naam, code, "#1f77b4"))).Waarde;
        var regeling = await _klanten.WeekregelingToevoegenAsync(klant, vanaf, weekuren);
        Assert.True(regeling.Geslaagd, string.Join("; ", regeling.Fouten));
        return klant;
    }

    private static DagOverzicht Dag(Jaaroverzicht overzicht, int maand, int dag) =>
        overzicht.Maanden[maand - 1].Dagen[dag - 1];

    [Theory]
    [InlineData(0)]
    [InlineData(10000)]
    public async Task Een_ongeldig_jaar_geeft_een_leeg_overzicht(int jaar)
    {
        await KlantMetRegelingAsync("Acme", "AC", 40m, new DateOnly(2026, 1, 1));

        var overzicht = await _overzicht.BerekenAsync(jaar);

        Assert.Empty(overzicht.Maanden);
    }

    [Fact]
    public async Task Het_laatste_geldige_jaar_loopt_tot_en_met_31_december_9999()
    {
        await KlantMetRegelingAsync("Acme", "AC", 40m, new DateOnly(2026, 1, 1));

        var overzicht = await _overzicht.BerekenAsync(9999);
        var laatsteDag = await _overzicht.DagTotaalAsync(DateOnly.MaxValue);

        Assert.Equal(DateOnly.MaxValue, overzicht.Maanden[^1].Dagen[^1].Datum);
        Assert.Equal(480, Assert.Single(laatsteDag.Dag.Klanten).TePresterenMinuten); // vrijdag 31/12/9999
    }

    [Theory]
    [InlineData("38", 456)]   // 7:36
    [InlineData("37.7", 452)] // 452,4 → 452
    [InlineData("37.9", 455)] // 454,8 → 455
    [InlineData("37.5", 450)] // 7:30
    [InlineData("37.75", 453)] // 2265 / 5, exact
    public async Task Dagwaarde_is_weekuren_gedeeld_door_vijf_afgerond_op_de_minuut(string weekuren, int verwachteMinuten)
    {
        var acme = await KlantMetRegelingAsync("Acme", "AC", decimal.Parse(weekuren, System.Globalization.CultureInfo.InvariantCulture), new DateOnly(2026, 1, 1));

        var overzicht = await _overzicht.BerekenAsync(2026);

        Assert.Equal(verwachteMinuten, Assert.Single(Dag(overzicht, 2, 3).Klanten, r => r.KlantId == acme).TePresterenMinuten);
    }

    [Fact]
    public async Task Alleen_op_de_gekozen_werkdagen_van_de_regeling_is_er_iets_te_presteren()
    {
        var acme = (await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 24m,
            Werkdagen.Maandag | Werkdagen.Woensdag | Werkdagen.Zaterdag);

        var overzicht = await _overzicht.BerekenAsync(2026);

        int TePresteren(int dag) => Dag(overzicht, 3, dag).Klanten.Where(k => k.KlantId == acme).Sum(k => k.TePresterenMinuten);
        // Maart 2026: ma 2, di 3, wo 4, do 5, vr 6, za 7, zo 8
        Assert.Equal([480, 0, 480, 0, 0, 480, 0], Enumerable.Range(2, 7).Select(TePresteren));
        Assert.Equal(480 * 13, overzicht.Maanden[2].Totalen.Single(t => t.KlantId == acme).TePresterenMinuten); // 5 ma + 4 wo + 4 za
    }

    [Fact]
    public async Task Een_feestdag_op_een_gekozen_werkdag_blijft_zonder_te_presteren_uren()
    {
        var acme = (await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 1, 1), 40m, Werkdagen.MaandagTotVrijdag);

        var overzicht = await _overzicht.BerekenAsync(2026);

        Assert.DoesNotContain(Dag(overzicht, 4, 6).Klanten, k => k.TePresterenMinuten > 0); // paasmaandag
    }

    [Fact]
    public async Task Regeling_die_midden_in_de_week_wisselt_geldt_vanaf_haar_datum()
    {
        var acme = await KlantMetRegelingAsync("Acme", "AC", 40m, new DateOnly(2026, 2, 1));
        await _klanten.WeekregelingToevoegenAsync(acme, new DateOnly(2026, 2, 11), 20m); // woensdag

        var overzicht = await _overzicht.BerekenAsync(2026);

        Assert.Equal(480, Assert.Single(Dag(overzicht, 2, 10).Klanten).TePresterenMinuten); // dinsdag
        Assert.Equal(240, Assert.Single(Dag(overzicht, 2, 11).Klanten).TePresterenMinuten); // woensdag
        Assert.Equal(240, Assert.Single(Dag(overzicht, 2, 12).Klanten).TePresterenMinuten); // donderdag
    }

    [Fact]
    public async Task Voor_de_eerste_regeling_is_er_niets_te_presteren()
    {
        await KlantMetRegelingAsync("Acme", "AC", 40m, new DateOnly(2026, 3, 2));

        var overzicht = await _overzicht.BerekenAsync(2026);

        Assert.Empty(Dag(overzicht, 2, 27).Klanten); // vrijdag vóór de regeling
        Assert.Single(Dag(overzicht, 3, 2).Klanten);  // maandag, eerste geldige dag
        Assert.Empty(overzicht.Maanden[1].Totalen);   // februari: geen totaal
    }

    [Fact]
    public async Task Maandtotaal_is_de_som_van_de_dagen()
    {
        var acme = await KlantMetRegelingAsync("Acme", "AC", 38m, new DateOnly(2026, 1, 1));
        var beta = await KlantMetRegelingAsync("Beta", "BE", 16m, new DateOnly(2026, 1, 1));

        var overzicht = await _overzicht.BerekenAsync(2026);

        // Februari 2026 telt 20 weekdagen (ma 2 t/m vr 27).
        var februari = overzicht.Maanden[1].Totalen;
        Assert.Equal(new KlantTotaal(acme, 0, 20 * 456), februari.Single(t => t.KlantId == acme)); // 152:00
        Assert.Equal(new KlantTotaal(beta, 0, 20 * 192), februari.Single(t => t.KlantId == beta)); // 64:00
    }

    [Fact]
    public async Task Klant_zonder_regeling_verschijnt_niet()
    {
        await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"));

        var overzicht = await _overzicht.BerekenAsync(2026);

        Assert.True(overzicht.HeeftKlanten);
        Assert.All(overzicht.Maanden, m => Assert.Empty(m.Totalen));
        Assert.All(overzicht.Maanden.SelectMany(m => m.Dagen), d => Assert.Empty(d.Klanten));
    }

    [Fact]
    public async Task Zonder_klanten_meldt_het_overzicht_dat_er_geen_klanten_zijn()
    {
        var overzicht = await _overzicht.BerekenAsync(2026);

        Assert.False(overzicht.HeeftKlanten);
        Assert.Equal(12, overzicht.Maanden.Count);
        Assert.Equal([31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31], overzicht.Maanden.Select(m => m.Dagen.Count));
    }

    [Fact]
    public async Task Vandaag_is_gemarkeerd()
    {
        var overzicht = await _overzicht.BerekenAsync(2026);

        var vandaag = Assert.Single(overzicht.Maanden.SelectMany(m => m.Dagen), d => d.IsVandaag);
        Assert.Equal(new DateOnly(2026, 2, 10), vandaag.Datum);
    }

    [Fact]
    public async Task Veertig_uur_geeft_acht_uur_op_weekdagen_en_niets_in_het_weekend()
    {
        var acme = await KlantMetRegelingAsync("Acme", "AC", 40m, new DateOnly(2026, 1, 1));

        var overzicht = await _overzicht.BerekenAsync(2026);

        // Maandag 2 t/m vrijdag 6 februari 2026
        foreach (var dag in new[] { 2, 3, 4, 5, 6 })
        {
            var regel = Assert.Single(Dag(overzicht, 2, dag).Klanten);
            Assert.Equal(new KlantDag(acme, GepresteerdeMinuten: 0, TePresterenMinuten: 480), regel);
            Assert.False(Dag(overzicht, 2, dag).IsWeekend);
        }
        // Zaterdag 7 en zondag 8 februari 2026
        foreach (var dag in new[] { 7, 8 })
        {
            Assert.Empty(Dag(overzicht, 2, dag).Klanten);
            Assert.True(Dag(overzicht, 2, dag).IsWeekend);
        }
    }
}
