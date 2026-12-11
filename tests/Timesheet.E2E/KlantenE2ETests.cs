using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

[Collection(AppCollectie.Naam)]
public sealed class KlantenE2ETests(AppFixture app)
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
    public async Task Klant_aanmaken_aanpassen_en_fouten_tonen()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        var rijen = pagina.Locator("table.lijst tbody tr");
        var fouten = pagina.Locator("ul.fouten");

        // Lege toestand
        await Expect(pagina.GetByText("Er zijn nog geen klanten.")).ToBeVisibleAsync();

        // Aanmaken: code wordt in hoofdletters bewaard en in de klantkleur getoond
        await VulInAsync(pagina, "Acme", "ac", "#2ca02c");
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(rijen.First).ToContainTextAsync("Acme");
        await Expect(rijen.First.Locator(".klantcode")).ToHaveTextAsync("AC");
        await Expect(rijen.First.Locator(".klantcode")).ToHaveCSSAsync("color", "rgb(44, 160, 44)");
        await pagina.ScreenshotAsync(new() { Path = Path.Combine(app.ScreenshotMap, "1-klant-aangemaakt.png"), FullPage = true });

        // Dubbele klantcode: Nederlandstalige fout, nog altijd één klant
        await VulInAsync(pagina, "Accent", "AC", "#ff7f0e");
        await Expect(fouten).ToContainTextAsync("Er bestaat al een klant met klantcode 'AC'.");
        await Expect(rijen).ToHaveCountAsync(1);
        await pagina.ScreenshotAsync(new() { Path = Path.Combine(app.ScreenshotMap, "2-dubbele-code.png"), FullPage = true });

        // Lege naam
        await VulInAsync(pagina, "", "BE", "#ff7f0e");
        await Expect(fouten).ToContainTextAsync("De naam is verplicht.");
        await Expect(rijen).ToHaveCountAsync(1);

        // Aanpassen: formulier wordt gevuld, nieuwe gegevens verschijnen in de lijst
        await rijen.First.GetByRole(AriaRole.Button, new() { Name = "Aanpassen" }).ClickAsync();
        await Expect(pagina.GetByRole(AriaRole.Heading, new() { Name = "Klant aanpassen" })).ToBeVisibleAsync();
        await Expect(pagina.GetByLabel("Naam")).ToHaveValueAsync("Acme");
        await VulInAsync(pagina, "Acme NV", "ACM", "#d62728");
        await Expect(pagina.GetByRole(AriaRole.Heading, new() { Name = "Nieuwe klant" })).ToBeVisibleAsync();
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(rijen.First).ToContainTextAsync("Acme NV");
        await Expect(rijen.First.Locator(".klantcode")).ToHaveTextAsync("ACM");

        // Blijft bewaard na herladen (databank, niet alleen schermtoestand)
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await Expect(rijen.First).ToContainTextAsync("Acme NV");
        await pagina.ScreenshotAsync(new() { Path = Path.Combine(app.ScreenshotMap, "3-klant-aangepast.png"), FullPage = true });
    }

    private static async Task VulInAsync(IPage pagina, string naam, string code, string kleur)
    {
        await pagina.GetByLabel("Naam").FillAsync(naam);
        await pagina.GetByLabel("Klantcode").FillAsync(code);
        await pagina.GetByLabel("Kleur").FillAsync(kleur);
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Opslaan" }).ClickAsync();
    }
}
