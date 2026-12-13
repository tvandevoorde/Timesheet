using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

/// <summary>Twee gebruikers in aparte browsersessies zien elkaars gegevens niet.</summary>
public sealed class GebruikersE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task B_ziet_de_klanten_en_uren_van_A_niet()
    {
        // A maakt een klant met weekregeling en project aan en registreert uren
        var paginaA = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(paginaA, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(paginaA, "Acme", "AC", "#d62728");
        await paginaA.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        await Expect(paginaA.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync("Acme");
        var detailVanA = new Uri(paginaA.Url).AbsolutePath;
        await paginaA.GetByLabel("Geldig vanaf").FillAsync("2026-01-01");
        await paginaA.GetByLabel("Weekuren").FillAsync("40");
        await paginaA.GetByRole(AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
        await Expect(paginaA.Locator("table.weekregelingen tbody tr")).ToHaveCountAsync(1);
        await paginaA.GetByLabel("Nieuw project").FillAsync("Algemeen");
        await paginaA.GetByRole(AriaRole.Button, new() { Name = "Toevoegen", Exact = true }).ClickAsync();
        await Expect(paginaA.Locator("table.projecten tbody tr")).ToHaveCountAsync(1);

        await AppFixture.OpenAsync(paginaA, "/registraties/2026-02-03");
        await paginaA.GetByLabel("Start", new() { Exact = true }).FillAsync("09:00");
        await paginaA.GetByLabel("Stop", new() { Exact = true }).FillAsync("12:00");
        await paginaA.GetByLabel("Omschrijving", new() { Exact = true }).FillAsync("Overleg");
        await paginaA.GetByRole(AriaRole.Button, new() { Name = "Registratie toevoegen" }).ClickAsync();
        await Expect(paginaA.Locator("table.registraties tbody tr")).ToHaveCountAsync(1);

        await AppFixture.OpenAsync(paginaA, "/jaar/2026");
        await Expect(JaaroverzichtE2ETests.Dag(paginaA, "2026-02-03").Locator(".regel")).ToHaveCountAsync(1);
        await Expect(paginaA.Locator(".maand[data-maand='2'] .maandtotaal")).ToContainTextAsync("AC 3:00/");

        // B meldt aan in een aparte browsercontext
        var paginaB = await app.NieuwePaginaAsync(AppFixture.TweedeToegelatenEmail);
        await AppFixture.OpenAsync(paginaB, "/instellingen/klanten");
        await Expect(paginaB.Locator(".aangemeld")).ToContainTextAsync(AppFixture.TweedeToegelatenEmail);
        await Expect(paginaB.GetByText("Er zijn nog geen klanten.")).ToBeVisibleAsync();
        await Expect(paginaB.Locator("table.lijst tbody tr")).ToHaveCountAsync(0);

        // Het jaaroverzicht van B is leeg
        await AppFixture.OpenAsync(paginaB, "/jaar/2026");
        await Expect(paginaB.Locator(".lege-toestand")).ToContainTextAsync("Er zijn nog geen klanten.");
        await Expect(paginaB.Locator(".regel")).ToHaveCountAsync(0);
        await Expect(paginaB.Locator("main")).Not.ToContainTextAsync("AC");
        await app.ScreenshotAsync(paginaB, "gebruikers-1-jaaroverzicht-b");

        // De detail-URL van A's klant toont bij B niets
        await AppFixture.OpenAsync(paginaB, detailVanA);
        await Expect(paginaB.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Klant niet gevonden");
        await Expect(paginaB.Locator("main")).Not.ToContainTextAsync("Acme");
        await Expect(paginaB.Locator("table.projecten")).ToHaveCountAsync(0);
        await app.ScreenshotAsync(paginaB, "gebruikers-2-klant-van-a");

        // A ziet zijn klant nog altijd
        await AppFixture.OpenAsync(paginaA, "/instellingen/klanten");
        await Expect(paginaA.Locator("table.lijst tbody tr")).ToHaveCountAsync(1);
    }
}
