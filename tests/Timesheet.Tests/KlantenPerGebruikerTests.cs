using Timesheet.Core.Diensten;

namespace Timesheet.Tests;

/// <summary>Klanten, projecten en weekregelingen zijn per <b>Gebruiker</b> gescheiden.</summary>
public sealed class KlantenPerGebruikerTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly KlantDienst _klantenA;
    private readonly KlantDienst _klantenB;

    public KlantenPerGebruikerTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        _klantenA = new KlantDienst(_db, klok, VasteGebruiker.In(_db, "a@voorbeeld.be"));
        _klantenB = new KlantDienst(_db, klok, VasteGebruiker.In(_db, "b@voorbeeld.be"));
    }

    public void Dispose() => _db.Dispose();

    private static async Task<int> KlantAsync(KlantDienst dienst, string naam = "Acme", string code = "AC") =>
        (await dienst.AanmakenAsync(new KlantInvoer(naam, code, "#1f77b4"))).Waarde;

    [Fact]
    public async Task B_ziet_de_klanten_van_A_niet()
    {
        var acme = await KlantAsync(_klantenA);

        Assert.Empty(await _klantenB.LijstAsync(inclusiefGearchiveerd: true));
        Assert.Null(await _klantenB.OphalenAsync(acme));
        Assert.Single(await _klantenA.LijstAsync());
    }

    [Fact]
    public async Task B_mag_dezelfde_code_en_naam_gebruiken_als_A()
    {
        await KlantAsync(_klantenA, "Acme", "AC");

        var resultaat = await _klantenB.AanmakenAsync(new KlantInvoer("acme", "ac", "#ff7f0e"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal("acme", Assert.Single(await _klantenB.LijstAsync()).Naam);
    }

    [Fact]
    public async Task B_mag_zijn_klant_aanpassen_naar_de_code_en_naam_van_A()
    {
        await KlantAsync(_klantenA, "Acme", "AC");
        var beta = await KlantAsync(_klantenB, "Beta", "BE");

        var resultaat = await _klantenB.AanpassenAsync(beta, new KlantInvoer("Acme", "AC", "#ff7f0e"));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal("AC", (await _klantenB.OphalenAsync(beta))!.Code);
    }
}
