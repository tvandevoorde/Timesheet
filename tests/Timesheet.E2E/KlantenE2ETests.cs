using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

public sealed class KlantenE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData("Jaaroverzicht", "Jaaroverzicht")]
    [InlineData("Registraties", "Registraties")]
    [InlineData("Afwezigheden", "Afwezigheden")]
    [InlineData("Klanten", "Klanten")]
    [InlineData("Feestdagen", "Feestdagen")]
    [InlineData("Algemeen", "Algemene instellingen")]
    public async Task Menubalk_opent_elk_onderdeel(string link, string titel)
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/");

        await pagina.Locator("nav.menubalk").GetByRole(AriaRole.Link, new() { Name = link, Exact = true }).ClickAsync();

        await Expect(pagina.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(titel);
    }

    [Fact]
    public async Task Klant_aanmaken_aanpassen_archiveren_en_verwijderen()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        var rijen = pagina.Locator("table.lijst tbody tr");
        var fouten = pagina.Locator("ul.fouten");

        // Lege toestand
        await Expect(pagina.GetByText("Er zijn nog geen klanten.")).ToBeVisibleAsync();

        // Aanmaken: code wordt in hoofdletters bewaard en in de klantkleur getoond
        await VulKlantInAsync(pagina, "Acme", "ac", "#2ca02c");
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(rijen.First).ToContainTextAsync("Acme");
        await Expect(rijen.First.Locator(".klantcode")).ToHaveTextAsync("AC");
        await Expect(rijen.First.Locator(".klantcode")).ToHaveCSSAsync("color", "rgb(44, 160, 44)");
        await app.ScreenshotAsync(pagina, "klant-1-aangemaakt");

        // Dubbele klantcode en lege naam: Nederlandstalige fouten, nog altijd één klant
        await VulKlantInAsync(pagina, "Accent", "AC", "#ff7f0e");
        await Expect(fouten).ToContainTextAsync("Er bestaat al een klant met klantcode 'AC'.");
        await VulKlantInAsync(pagina, "", "BE", "#ff7f0e");
        await Expect(fouten).ToContainTextAsync("De naam is verplicht.");
        await Expect(rijen).ToHaveCountAsync(1);

        // Aanpassen op de detailpagina
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        await Expect(pagina.GetByLabel("Naam")).ToHaveValueAsync("Acme");
        await VulKlantInAsync(pagina, "Acme NV", "ACM", "#d62728");
        await Expect(pagina.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync("Acme NV");

        // Archiveren: verdwijnt uit de standaardlijst, verschijnt met filter
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Archiveren" }).ClickAsync();
        await Expect(pagina.Locator(".label-gearchiveerd")).ToBeVisibleAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await Expect(rijen).ToHaveCountAsync(0);
        await pagina.GetByLabel("Toon gearchiveerde").CheckAsync();
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(rijen.First).ToContainTextAsync("Gearchiveerd");
        await app.ScreenshotAsync(pagina, "klant-2-gearchiveerd");

        // Verwijderen (zonder projecten) na bevestiging
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme NV" }).ClickAsync();
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Verwijderen" }).ClickAsync();
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Ja, verwijderen" }).ClickAsync();
        await Expect(pagina).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/instellingen/klanten$"));
        await Expect(pagina.GetByText("Er zijn nog geen klanten.")).ToBeVisibleAsync();
    }

    internal static async Task VulKlantInAsync(IPage pagina, string naam, string code, string kleur)
    {
        await pagina.GetByLabel("Naam").FillAsync(naam);
        await pagina.GetByLabel("Klantcode").FillAsync(code);
        await pagina.GetByLabel("Kleur").FillAsync(kleur);
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Opslaan" }).ClickAsync();
    }
}
