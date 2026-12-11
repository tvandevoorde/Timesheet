using Timesheet.Core.Diensten;

namespace Timesheet.Tests;

public sealed class KlantenTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly KlantDienst _klanten;

    public KlantenTests() => _klanten = new KlantDienst(_db);

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Aangemaakte_klant_staat_in_de_lijst()
    {
        var resultaat = await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var klant = Assert.Single(await _klanten.LijstAsync());
        Assert.Equal("Acme", klant.Naam);
        Assert.Equal("AC", klant.Code);
        Assert.Equal("#1f77b4", klant.Kleur);
    }

    [Fact]
    public async Task Klant_met_bestaande_code_wordt_geweigerd()
    {
        await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"));

        var resultaat = await _klanten.AanmakenAsync(new KlantInvoer("Accent", "ac", "#ff7f0e"));

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("code", StringComparison.OrdinalIgnoreCase));
        Assert.Single(await _klanten.LijstAsync());
    }

    [Fact]
    public async Task Aangepaste_klant_toont_de_nieuwe_gegevens()
    {
        var id = (await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;

        var resultaat = await _klanten.AanpassenAsync(id, new KlantInvoer("Acme NV", "AC", "#2ca02c"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var klant = await _klanten.OphalenAsync(id);
        Assert.NotNull(klant);
        Assert.Equal(new KlantItem(id, "Acme NV", "AC", "#2ca02c"), klant);
    }

    [Fact]
    public async Task Aanpassen_naar_de_code_van_een_andere_klant_wordt_geweigerd()
    {
        await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"));
        var id = (await _klanten.AanmakenAsync(new KlantInvoer("Beta", "BE", "#ff7f0e"))).Waarde;

        var resultaat = await _klanten.AanpassenAsync(id, new KlantInvoer("Beta", "AC", "#ff7f0e"));

        Assert.False(resultaat.Geslaagd);
        Assert.Equal("BE", (await _klanten.OphalenAsync(id))!.Code);
    }

    [Fact]
    public async Task Aanpassen_van_een_onbestaande_klant_wordt_geweigerd()
    {
        var resultaat = await _klanten.AanpassenAsync(999, new KlantInvoer("Acme", "AC", "#1f77b4"));

        Assert.False(resultaat.Geslaagd);
    }

    [Theory]
    [InlineData("Acme", "ACMEX", "#1f77b4", "code")]
    [InlineData("  ", "AC", "#1f77b4", "naam")]
    [InlineData("Acme", "", "#1f77b4", "code")]
    [InlineData("Acme", "AC", "blauw", "kleur")]
    [InlineData("Acme", "AC", "#12345", "kleur")]
    public async Task Ongeldige_klant_wordt_geweigerd(string naam, string code, string kleur, string veld)
    {
        var resultaat = await _klanten.AanmakenAsync(new KlantInvoer(naam, code, kleur));

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains(veld, StringComparison.OrdinalIgnoreCase));
        Assert.Empty(await _klanten.LijstAsync());
    }

    [Fact]
    public async Task Klant_met_bestaande_naam_wordt_geweigerd()
    {
        await _klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"));

        var resultaat = await _klanten.AanmakenAsync(new KlantInvoer("acme ", "ACM", "#ff7f0e"));

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("naam", StringComparison.OrdinalIgnoreCase));
        Assert.Single(await _klanten.LijstAsync());
    }
}
