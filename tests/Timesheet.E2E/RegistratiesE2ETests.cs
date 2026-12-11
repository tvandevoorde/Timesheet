using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

public sealed class RegistratiesE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Registraties_invoeren_aanpassen_verwijderen_en_in_het_jaaroverzicht_zien()
    {
        var pagina = await app.NieuwePaginaAsync();

        // Klant met 40 u/week vanaf 01/01/2026 en twee projecten
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, "Acme", "AC", "#d62728");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        await pagina.GetByLabel("Geldig vanaf").FillAsync("2026-01-01");
        await pagina.GetByLabel("Weekuren").FillAsync("40");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
        await Expect(pagina.Locator("table.weekregelingen tbody tr")).ToHaveCountAsync(1);
        var projecten = pagina.Locator("table.projecten tbody tr");
        foreach (var (naam, aantal) in new[] { ("Algemeen", 1), ("Support", 2) })
        {
            await pagina.GetByLabel("Nieuw project").FillAsync(naam);
            await pagina.GetByRole(AriaRole.Button, new() { Name = "Toevoegen", Exact = true }).ClickAsync();
            await Expect(projecten).ToHaveCountAsync(aantal);
        }

        // Registratiescherm van dinsdag 03/02/2026; de enige klant is al gekozen
        await AppFixture.OpenAsync(pagina, "/registraties/2026-02-03");
        await Expect(pagina.GetByLabel("Datum", new() { Exact = true })).ToHaveValueAsync("2026-02-03");
        await Expect(pagina.Locator(".actieve-dag")).ToHaveTextAsync("dinsdag 3 februari 2026");
        await Expect(pagina.GetByText("Er zijn nog geen registraties op deze dag.")).ToBeVisibleAsync();
        await Expect(pagina.GetByRole(AriaRole.Combobox, new() { Name = "Klant" })).ToHaveValueAsync(new Regex(@"^\d+$"));

        var rijen = pagina.Locator("table.registraties tbody tr");
        var fouten = pagina.Locator("ul.fouten");
        var dagtotaal = pagina.Locator(".dagtotaal .regel");
        await Expect(dagtotaal).ToHaveTextAsync("AC 0:00/8:00");

        // Toevoegen, met live duur
        await pagina.GetByRole(AriaRole.Combobox, new() { Name = "Project" }).SelectOptionAsync(new SelectOptionValue { Label = "Support" });
        await pagina.GetByLabel("Start", new() { Exact = true }).FillAsync("09:00");
        await pagina.GetByLabel("Stop", new() { Exact = true }).FillAsync("12:30");
        await Expect(pagina.Locator(".duur output")).ToHaveTextAsync("3:30");
        await pagina.GetByLabel("Omschrijving", new() { Exact = true }).FillAsync("Ticket 42");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Registratie toevoegen" }).ClickAsync();
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(rijen.First).ToContainTextAsync("09:00–12:30");
        await Expect(rijen.First).ToContainTextAsync("AC");
        await Expect(rijen.First).ToContainTextAsync("Support");
        await Expect(rijen.First).ToContainTextAsync("Ticket 42");
        await Expect(rijen.First).ToContainTextAsync("3:30");
        await Expect(dagtotaal).ToHaveTextAsync("AC 3:30/8:00");
        // Het formulier sluit aan op de vorige registratie
        await Expect(pagina.GetByLabel("Start", new() { Exact = true })).ToHaveValueAsync("12:30");

        // Overlap wordt geweigerd
        await pagina.GetByLabel("Start", new() { Exact = true }).FillAsync("12:00");
        await pagina.GetByLabel("Stop", new() { Exact = true }).FillAsync("13:00");
        await pagina.GetByLabel("Omschrijving", new() { Exact = true }).FillAsync("Overleg");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Registratie toevoegen" }).ClickAsync();
        await Expect(fouten).ToContainTextAsync("Deze registratie overlapt met AC 09:00–12:30.");
        await Expect(rijen).ToHaveCountAsync(1);
        await app.ScreenshotAsync(pagina, "registraties-1-overlap");

        // Tweede registratie na de middag
        await pagina.GetByLabel("Start", new() { Exact = true }).FillAsync("13:00");
        await pagina.GetByLabel("Stop", new() { Exact = true }).FillAsync("17:00");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Registratie toevoegen" }).ClickAsync();
        await Expect(rijen).ToHaveCountAsync(2);
        await Expect(fouten).ToHaveCountAsync(0);
        await Expect(dagtotaal).ToHaveTextAsync("AC 7:30/8:00");

        // Aanpassen
        var namiddag = rijen.Filter(new() { HasText = "13:00–17:00" });
        await namiddag.GetByRole(AriaRole.Button, new() { Name = "Aanpassen" }).ClickAsync();
        await Expect(pagina.GetByLabel("Omschrijving", new() { Exact = true })).ToHaveValueAsync("Overleg");
        await pagina.GetByLabel("Stop", new() { Exact = true }).FillAsync("16:00");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Registratie opslaan" }).ClickAsync();
        await Expect(rijen.Filter(new() { HasText = "13:00–16:00" })).ToHaveCountAsync(1);
        await Expect(dagtotaal).ToHaveTextAsync("AC 6:30/8:00");
        await app.ScreenshotAsync(pagina, "registraties-2-dag");

        // Verwijderen na bevestiging
        var voormiddag = rijen.Filter(new() { HasText = "09:00–12:30" });
        await voormiddag.GetByRole(AriaRole.Button, new() { Name = "Verwijderen" }).ClickAsync();
        await voormiddag.GetByRole(AriaRole.Button, new() { Name = "Ja" }).ClickAsync();
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(dagtotaal).ToHaveTextAsync("AC 3:00/8:00");

        // Dagnavigatie
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Volgende dag ▶" }).ClickAsync();
        await Expect(pagina.GetByLabel("Datum", new() { Exact = true })).ToHaveValueAsync("2026-02-04");
        await Expect(rijen).ToHaveCountAsync(0);
        await pagina.GetByLabel("Datum", new() { Exact = true }).FillAsync("2026-02-07");
        await Expect(pagina).ToHaveURLAsync(new Regex("/registraties/2026-02-07$"));
        await Expect(pagina.Locator(".dagtotaal")).ToHaveCountAsync(0); // zaterdag zonder uren
        await pagina.GetByRole(AriaRole.Link, new() { Name = "◀ Vorige dag" }).ClickAsync();
        await Expect(pagina.GetByLabel("Datum", new() { Exact = true })).ToHaveValueAsync("2026-02-06");

        // Jaaroverzicht: dagcel en maandtotaal (20 weekdagen à 8:00 in februari)
        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        var dinsdag = pagina.Locator("li.dag[data-datum='2026-02-03']");
        await Expect(dinsdag.Locator(".regel")).ToHaveTextAsync("AC 3:00/8:00");
        await Expect(pagina.Locator(".maand[data-maand='2'] .maandtotaal")).ToHaveTextAsync("AC 3:00/160:00");

        // Klik op een dag opent het registratiescherm van die datum
        await dinsdag.GetByRole(AriaRole.Link).ClickAsync();
        await Expect(pagina).ToHaveURLAsync(new Regex("/registraties/2026-02-03$"));
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(rijen.First).ToContainTextAsync("13:00–16:00");
    }
}
