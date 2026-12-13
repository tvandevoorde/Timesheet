using Timesheet.Core.Diensten;

namespace Timesheet.Tests;

public sealed class ProjectenTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly KlantDienst _klanten;

    public ProjectenTests() => _klanten = new KlantDienst(_db, VasteKlok.Op(2026, 2, 10), _db.Standaardgebruiker);

    public void Dispose() => _db.Dispose();

    private async Task<int> KlantAsync(string naam, string code) =>
        (await _klanten.AanmakenAsync(new KlantInvoer(naam, code, "#1f77b4"))).Waarde;

    [Fact]
    public async Task Toegevoegd_project_staat_bij_zijn_klant()
    {
        var acme = await KlantAsync("Acme", "AC");
        var beta = await KlantAsync("Beta", "BE");

        var resultaat = await _klanten.ProjectToevoegenAsync(acme, "Website");

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var project = Assert.Single(await _klanten.ProjectenAsync(acme));
        Assert.Equal(new ProjectItem(resultaat.Waarde, acme, "Website", Gearchiveerd: false), project);
        Assert.Empty(await _klanten.ProjectenAsync(beta));
    }

    [Fact]
    public async Task Dubbele_projectnaam_binnen_dezelfde_klant_wordt_geweigerd()
    {
        var acme = await KlantAsync("Acme", "AC");
        await _klanten.ProjectToevoegenAsync(acme, "Website");

        var resultaat = await _klanten.ProjectToevoegenAsync(acme, " website ");

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("Website", StringComparison.OrdinalIgnoreCase));
        Assert.Single(await _klanten.ProjectenAsync(acme));
    }

    [Fact]
    public async Task Zelfde_projectnaam_bij_een_andere_klant_mag()
    {
        var acme = await KlantAsync("Acme", "AC");
        var beta = await KlantAsync("Beta", "BE");
        await _klanten.ProjectToevoegenAsync(acme, "Website");

        var resultaat = await _klanten.ProjectToevoegenAsync(beta, "Website");

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
    }

    [Fact]
    public async Task Project_zonder_naam_wordt_geweigerd()
    {
        var acme = await KlantAsync("Acme", "AC");

        var resultaat = await _klanten.ProjectToevoegenAsync(acme, "   ");

        Assert.False(resultaat.Geslaagd);
        Assert.Empty(await _klanten.ProjectenAsync(acme));
    }

    [Fact]
    public async Task Hernoemd_project_toont_de_nieuwe_naam()
    {
        var acme = await KlantAsync("Acme", "AC");
        var id = (await _klanten.ProjectToevoegenAsync(acme, "Website")).Waarde;

        var resultaat = await _klanten.ProjectHernoemenAsync(id, "Webshop");

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal("Webshop", Assert.Single(await _klanten.ProjectenAsync(acme)).Naam);
    }

    [Fact]
    public async Task Hernoemen_naar_een_bestaande_projectnaam_wordt_geweigerd()
    {
        var acme = await KlantAsync("Acme", "AC");
        await _klanten.ProjectToevoegenAsync(acme, "Website");
        var id = (await _klanten.ProjectToevoegenAsync(acme, "Onderhoud")).Waarde;

        var resultaat = await _klanten.ProjectHernoemenAsync(id, "WEBSITE");

        Assert.False(resultaat.Geslaagd);
        Assert.Equal(["Onderhoud", "Website"], (await _klanten.ProjectenAsync(acme)).Select(p => p.Naam));
    }

    [Fact]
    public async Task Gearchiveerd_project_verschijnt_alleen_met_filter()
    {
        var acme = await KlantAsync("Acme", "AC");
        var website = (await _klanten.ProjectToevoegenAsync(acme, "Website")).Waarde;
        await _klanten.ProjectToevoegenAsync(acme, "Onderhoud");

        var resultaat = await _klanten.ProjectArchiverenAsync(website, gearchiveerd: true);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal(["Onderhoud"], (await _klanten.ProjectenAsync(acme)).Select(p => p.Naam));
        var alle = await _klanten.ProjectenAsync(acme, inclusiefGearchiveerd: true);
        Assert.True(alle.Single(p => p.Id == website).Gearchiveerd);

        await _klanten.ProjectArchiverenAsync(website, gearchiveerd: false);
        Assert.Equal(2, (await _klanten.ProjectenAsync(acme)).Count);
    }

    [Fact]
    public async Task Klant_archiveren_laat_zijn_projecten_ongemoeid()
    {
        var acme = await KlantAsync("Acme", "AC");
        var website = (await _klanten.ProjectToevoegenAsync(acme, "Website")).Waarde;

        await _klanten.ArchiverenAsync(acme, gearchiveerd: true);

        Assert.Equal(new ProjectItem(website, acme, "Website", Gearchiveerd: false), Assert.Single(await _klanten.ProjectenAsync(acme)));
        var klant = await _klanten.OphalenAsync(acme);
        Assert.Equal(("Acme", "AC", "#1f77b4"), (klant!.Naam, klant.Code, klant.Kleur));
    }

    [Fact]
    public async Task Klant_met_projecten_verwijderen_wordt_geweigerd()
    {
        var acme = await KlantAsync("Acme", "AC");
        await _klanten.ProjectToevoegenAsync(acme, "Website");

        var resultaat = await _klanten.VerwijderenAsync(acme);

        Assert.False(resultaat.Geslaagd);
        Assert.Contains(resultaat.Fouten, f => f.Contains("project", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(await _klanten.OphalenAsync(acme));
    }

    [Fact]
    public async Task Klant_zonder_verwijzingen_verwijderen_lukt()
    {
        var acme = await KlantAsync("Acme", "AC");

        var resultaat = await _klanten.VerwijderenAsync(acme);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Null(await _klanten.OphalenAsync(acme));
    }

    [Fact]
    public async Task Project_zonder_verwijzingen_verwijderen_lukt_en_daarna_de_klant_ook()
    {
        var acme = await KlantAsync("Acme", "AC");
        var website = (await _klanten.ProjectToevoegenAsync(acme, "Website")).Waarde;

        var resultaat = await _klanten.ProjectVerwijderenAsync(website);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Empty(await _klanten.ProjectenAsync(acme, inclusiefGearchiveerd: true));
        Assert.True((await _klanten.VerwijderenAsync(acme)).Geslaagd);
    }

    [Fact]
    public async Task Klant_met_alleen_gearchiveerde_projecten_verwijderen_wordt_geweigerd()
    {
        var acme = await KlantAsync("Acme", "AC");
        var website = (await _klanten.ProjectToevoegenAsync(acme, "Website")).Waarde;
        await _klanten.ProjectArchiverenAsync(website, gearchiveerd: true);

        var resultaat = await _klanten.VerwijderenAsync(acme);

        Assert.False(resultaat.Geslaagd);
    }

    [Fact]
    public async Task Project_bij_onbestaande_klant_wordt_geweigerd()
    {
        var resultaat = await _klanten.ProjectToevoegenAsync(999, "Website");

        Assert.False(resultaat.Geslaagd);
    }
}
