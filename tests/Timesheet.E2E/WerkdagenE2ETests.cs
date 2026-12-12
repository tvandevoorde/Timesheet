using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

/// <summary>Een weekregeling geldt op de gekozen werkdagen; de dagwaarde is de weekuren gedeeld door hun aantal.</summary>
public sealed class WerkdagenE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Werkdagen_kiezen_bij_een_weekregeling_en_het_effect_in_het_jaaroverzicht_zien()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, "Acme", "AC", "#2ca02c");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        var regelingen = pagina.Locator("table.weekregelingen tbody tr");

        // Standaard maandag tot vrijdag aangevinkt
        foreach (var dag in new[] { "maandag", "dinsdag", "woensdag", "donderdag", "vrijdag" })
            await Expect(Werkdag(pagina, dag)).ToBeCheckedAsync();
        await Expect(Werkdag(pagina, "zaterdag")).Not.ToBeCheckedAsync();
        await Expect(Werkdag(pagina, "zondag")).Not.ToBeCheckedAsync();

        // 24 u op maandag, woensdag en zaterdag → 8:00 per dag
        await pagina.GetByLabel("Geldig vanaf").FillAsync("2026-01-01");
        await pagina.GetByLabel("Weekuren").FillAsync("24");
        await Werkdag(pagina, "dinsdag").UncheckAsync();
        await Werkdag(pagina, "donderdag").UncheckAsync();
        await Werkdag(pagina, "vrijdag").UncheckAsync();
        await Werkdag(pagina, "zaterdag").CheckAsync();
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
        await Expect(regelingen).ToHaveCountAsync(1);
        await Expect(regelingen.First).ToContainTextAsync("ma wo za");
        await Expect(regelingen.First).ToContainTextAsync("8:00/dag");

        // Na toevoegen staat het formulier weer op maandag tot vrijdag; aanpassen toont de gekozen dagen
        await Expect(Werkdag(pagina, "zaterdag")).Not.ToBeCheckedAsync();
        await regelingen.First.GetByRole(AriaRole.Button, new() { Name = "Aanpassen" }).ClickAsync();
        await Expect(Werkdag(pagina, "zaterdag")).ToBeCheckedAsync();
        await Expect(Werkdag(pagina, "dinsdag")).Not.ToBeCheckedAsync();
        await app.ScreenshotAsync(pagina, "werkdagen-1-klant");

        // Geen enkele werkdag → foutmelding
        foreach (var dag in new[] { "maandag", "woensdag", "zaterdag" })
            await Werkdag(pagina, dag).UncheckAsync();
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Regeling opslaan" }).ClickAsync();
        await Expect(pagina.Locator("ul.fouten")).ToContainTextAsync("Kies minstens één werkdag.");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Annuleren" }).ClickAsync();

        // Maart 2026: 5 maandagen + 4 woensdagen + 4 zaterdagen = 13 × 8:00
        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        await Expect(pagina.Locator(".maand[data-maand='3'] .maandtotaal")).ToHaveTextAsync("AC 0:00/104:00");
        await app.ScreenshotAsync(pagina, "werkdagen-2-jaaroverzicht");
    }

    private static ILocator Werkdag(IPage pagina, string naam) =>
        pagina.GetByRole(AriaRole.Checkbox, new() { Name = naam, Exact = true });
}
