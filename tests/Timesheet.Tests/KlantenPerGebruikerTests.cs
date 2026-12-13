using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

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

    /// <summary>B krijgt bij A's id dezelfde fout als bij een onbestaand id, en A's gegevens blijven ongewijzigd.</summary>
    private static async Task AlsOnbestaandAsync(Func<int, Task<Resultaat>> actie, int idVanA)
    {
        var onbestaand = await actie(999);
        var vanA = await actie(idVanA);

        Assert.False(vanA.Geslaagd);
        Assert.Equal(onbestaand.Fouten, vanA.Fouten);
    }

    [Fact]
    public async Task B_kan_de_klant_van_A_niet_aanpassen_archiveren_of_verwijderen()
    {
        var acme = await KlantAsync(_klantenA, "Acme", "AC");

        await AlsOnbestaandAsync(id => _klantenB.AanpassenAsync(id, new KlantInvoer("Gekaapt", "GK", "#000000")), acme);
        await AlsOnbestaandAsync(id => _klantenB.ArchiverenAsync(id, gearchiveerd: true), acme);
        await AlsOnbestaandAsync(_klantenB.VerwijderenAsync, acme);

        Assert.Equal(new KlantItem(acme, "Acme", "AC", "#1f77b4", Gearchiveerd: false, HuidigeWeekMinuten: null),
            await _klantenA.OphalenAsync(acme));
    }

    [Fact]
    public async Task B_ziet_en_beheert_de_projecten_van_A_niet()
    {
        var acme = await KlantAsync(_klantenA);
        var website = (await _klantenA.ProjectToevoegenAsync(acme, "Website")).Waarde;

        Assert.Empty(await _klantenB.ProjectenAsync(acme, inclusiefGearchiveerd: true));
        await AlsOnbestaandAsync(async id => await _klantenB.ProjectToevoegenAsync(id, "Indringer"), acme);
        await AlsOnbestaandAsync(id => _klantenB.ProjectHernoemenAsync(id, "Gekaapt"), website);
        await AlsOnbestaandAsync(id => _klantenB.ProjectArchiverenAsync(id, gearchiveerd: true), website);
        await AlsOnbestaandAsync(_klantenB.ProjectVerwijderenAsync, website);

        Assert.Equal([new ProjectItem(website, acme, "Website", Gearchiveerd: false)],
            await _klantenA.ProjectenAsync(acme, inclusiefGearchiveerd: true));
    }

    [Fact]
    public async Task B_ziet_en_beheert_de_weekregelingen_van_A_niet()
    {
        var acme = await KlantAsync(_klantenA);
        var vanaf = new DateOnly(2026, 1, 1);
        var regeling = (await _klantenA.WeekregelingToevoegenAsync(acme, vanaf, 38m)).Waarde;

        Assert.Empty(await _klantenB.WeekregelingenAsync(acme));
        await AlsOnbestaandAsync(async id => await _klantenB.WeekregelingToevoegenAsync(id, new DateOnly(2026, 3, 1), 20m), acme);
        await AlsOnbestaandAsync(id => _klantenB.WeekregelingAanpassenAsync(id, vanaf, 1m, Werkdagen.MaandagTotVrijdag), regeling);
        await AlsOnbestaandAsync(_klantenB.WeekregelingVerwijderenAsync, regeling);

        var vanA = Assert.Single(await _klantenA.WeekregelingenAsync(acme));
        Assert.Equal((regeling, vanaf, 38 * 60), (vanA.Id, vanA.GeldigVanaf, vanA.WeekMinuten));
    }

    [Fact]
    public async Task Archiveren_en_verwijderregels_werken_ongewijzigd_naast_een_andere_gebruiker()
    {
        await KlantAsync(_klantenB, "Acme", "AC");
        var acme = await KlantAsync(_klantenA, "Acme", "AC");
        var website = (await _klantenA.ProjectToevoegenAsync(acme, "Website")).Waarde;

        var verwijderen = await _klantenA.VerwijderenAsync(acme);
        Assert.False(verwijderen.Geslaagd);
        Assert.Contains(verwijderen.Fouten, f => f.Contains("Archiveer", StringComparison.Ordinal));

        Assert.True((await _klantenA.ArchiverenAsync(acme, gearchiveerd: true)).Geslaagd);
        Assert.Empty(await _klantenA.LijstAsync());
        Assert.True(Assert.Single(await _klantenA.LijstAsync(inclusiefGearchiveerd: true)).Gearchiveerd);

        Assert.True((await _klantenA.ProjectVerwijderenAsync(website)).Geslaagd);
        Assert.True((await _klantenA.VerwijderenAsync(acme)).Geslaagd);
        Assert.Empty(await _klantenA.LijstAsync(inclusiefGearchiveerd: true));
        Assert.False(Assert.Single(await _klantenB.LijstAsync()).Gearchiveerd);
    }
}
