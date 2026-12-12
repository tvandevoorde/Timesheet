using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

/// <summary>Belgisch-Nederlandse notatie in de invoervelden die de app zelf beheert.</summary>
public sealed class LocaleE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Weekuren_worden_met_een_decimale_komma_ingevoerd_en_getoond()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, "Acme", "AC", "#2ca02c");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        var regelingen = pagina.Locator("table.weekregelingen tbody tr");
        var fouten = pagina.Locator("ul.fouten");

        // Komma als decimaalteken
        await VoegRegelingToeAsync(pagina, "2026-01-01", "37,5");
        await Expect(regelingen).ToHaveCountAsync(1);
        await Expect(regelingen.First).ToContainTextAsync("37,5 u");
        await Expect(regelingen.First).ToContainTextAsync("7:30/dag");

        // Een punt is ook een decimaalteken, nooit een duizendtalscheiding (37.5 mag geen 375 worden)
        await VoegRegelingToeAsync(pagina, "2026-03-02", "37.75");
        await Expect(regelingen).ToHaveCountAsync(2);
        await Expect(regelingen.Filter(new() { HasText = "02/03/2026" })).ToContainTextAsync("37,75 u");

        // Aanpassen toont de waarde met een komma
        await regelingen.Filter(new() { HasText = "01/01/2026" }).GetByRole(AriaRole.Button, new() { Name = "Aanpassen" }).ClickAsync();
        await Expect(pagina.GetByLabel("Weekuren")).ToHaveValueAsync("37,5");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Annuleren" }).ClickAsync();

        // Geen getal → foutmelding, niets opgeslagen
        await VoegRegelingToeAsync(pagina, "2026-06-01", "veertig");
        await Expect(fouten).ToContainTextAsync("37,5");
        await Expect(regelingen).ToHaveCountAsync(2);

        // Een negatief getal krijgt de bereikmelding van de klantdienst
        await VoegRegelingToeAsync(pagina, "2026-06-01", "-5");
        await Expect(fouten).ToContainTextAsync("tussen 0 en 168");
        await Expect(regelingen).ToHaveCountAsync(2);
        await app.ScreenshotAsync(pagina, "locale-1-weekuren");
    }

    [Fact]
    public async Task Algemene_instellingen_leggen_de_notatie_van_datum_en_tijdvelden_uit()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/algemeen");

        await Expect(pagina.Locator(".notatie")).ToContainTextAsync("Nederlands (België)");
    }

    private static async Task VoegRegelingToeAsync(IPage pagina, string vanaf, string uren)
    {
        await pagina.GetByLabel("Geldig vanaf").FillAsync(vanaf);
        await pagina.GetByLabel("Weekuren").FillAsync(uren);
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
    }
}
