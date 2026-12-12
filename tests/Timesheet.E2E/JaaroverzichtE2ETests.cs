using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

public sealed class JaaroverzichtE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Weekregeling_instellen_en_te_presteren_uren_in_het_jaaroverzicht_zien()
    {
        var pagina = await app.NieuwePaginaAsync();

        // Zonder klanten: boodschap met link naar Klanten
        await AppFixture.OpenAsync(pagina, "/");
        await Expect(pagina.Locator(".lege-toestand")).ToContainTextAsync("Er zijn nog geen klanten.");
        await pagina.Locator(".lege-toestand").GetByRole(AriaRole.Link, new() { Name = "Instellingen → Klanten" }).ClickAsync();
        await Expect(pagina.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Klanten");

        // Klant met weekregeling 38 u vanaf 01/01/2026
        await KlantenE2ETests.VulKlantInAsync(pagina, "Acme", "AC", "#2ca02c");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        var regelingen = pagina.Locator("table.weekregelingen tbody tr");
        await VoegRegelingToeAsync(pagina, "2026-01-01", "38");
        await Expect(regelingen).ToHaveCountAsync(1);
        await Expect(regelingen.First).ToContainTextAsync("01/01/2026");
        await Expect(regelingen.First).ToContainTextAsync("38 u");
        await Expect(regelingen.First).ToContainTextAsync("7:36/dag");

        // Tweede regeling vanaf woensdag 11/02/2026: 20 u
        await VoegRegelingToeAsync(pagina, "2026-02-11", "20");
        await Expect(regelingen).ToHaveCountAsync(2);
        await app.ScreenshotAsync(pagina, "jaaroverzicht-1-weekregelingen");

        // Klantenlijst toont de weekuren die vandaag gelden
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await Expect(pagina.Locator("table.lijst tbody tr").First).ToContainTextAsync("20 u");

        // Jaaroverzicht 2026
        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        await Expect(pagina.Locator(".actief-jaar")).ToHaveTextAsync("2026");
        await Expect(pagina.Locator(".maand")).ToHaveCountAsync(12);
        await Expect(pagina.Locator(".maand").First.Locator("h2")).ToHaveTextAsync("januari");

        await Expect(Dag(pagina, "2026-02-10").Locator(".regel")).ToHaveTextAsync("AC 0:00/7:36"); // dinsdag
        await Expect(Dag(pagina, "2026-02-11").Locator(".regel")).ToHaveTextAsync("AC 0:00/4:00"); // woensdag, nieuwe regeling
        await Expect(Dag(pagina, "2026-02-07")).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bweekend\b"));
        await Expect(Dag(pagina, "2026-02-07").Locator(".regel")).ToHaveCountAsync(0);

        // Februari: 7 weekdagen à 7:36 (2–10/02) + 13 à 4:00 (11–27/02) = 53:12 + 52:00 = 105:12
        await Expect(pagina.Locator(".maand[data-maand='2'] .maandtotaal")).ToHaveTextAsync("AC 0:00/105:12");
        await app.ScreenshotAsync(pagina, "jaaroverzicht-2-raster");

        // Jaarnavigatie
        await pagina.GetByRole(AriaRole.Link, new() { Name = "2027 ▶" }).ClickAsync();
        await Expect(pagina.Locator(".actief-jaar")).ToHaveTextAsync("2027");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "◀ 2026" }).ClickAsync();
        await Expect(pagina.Locator(".actief-jaar")).ToHaveTextAsync("2026");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "◀ 2025" }).ClickAsync();
        await Expect(pagina.Locator(".actief-jaar")).ToHaveTextAsync("2025");
        await Expect(pagina.Locator(".regel")).ToHaveCountAsync(0); // vóór de eerste regeling
    }

    internal static ILocator Dag(IPage pagina, string datum) => pagina.Locator($"li.dag[data-datum='{datum}']");

    private static async Task VoegRegelingToeAsync(IPage pagina, string vanaf, string uren)
    {
        await pagina.GetByLabel("Geldig vanaf").FillAsync(vanaf);
        await pagina.GetByLabel("Weekuren").FillAsync(uren);
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
    }
}
