using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

public sealed class AfwezighedenE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Afwezigheden_invoeren_aanpassen_verwijderen_en_in_het_jaaroverzicht_zien()
    {
        var pagina = await app.NieuwePaginaAsync();

        // Klant met 40 u/week vanaf 01/01/2026 en één project
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, "Acme", "AC", "#d62728");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        await pagina.GetByLabel("Geldig vanaf").FillAsync("2026-01-01");
        await pagina.GetByLabel("Weekuren").FillAsync("40");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
        await Expect(pagina.Locator("table.weekregelingen tbody tr")).ToHaveCountAsync(1);
        await pagina.GetByLabel("Nieuw project").FillAsync("Algemeen");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Toevoegen", Exact = true }).ClickAsync();
        await Expect(pagina.Locator("table.projecten tbody tr")).ToHaveCountAsync(1);

        await AppFixture.OpenAsync(pagina, "/afwezigheden/2026");
        var rijen = pagina.Locator("table.afwezigheden tbody tr");
        var fouten = pagina.Locator("ul.fouten");
        var totalen = pagina.Locator(".afwezigheid-totalen");
        await Expect(totalen).ToHaveTextAsync("Geen afwezigheden in 2026.");

        // Verlof van maandag 2 tot zondag 8 februari: weekend overgeslagen
        await VoegToeAsync(pagina, "Verlof", "2026-02-02", "2026-02-08");
        await Expect(rijen).ToHaveCountAsync(5);
        await Expect(pagina.Locator("p.melding")).ToContainTextAsync("5 dagen toegevoegd.");
        await Expect(pagina.Locator("p.melding")).ToContainTextAsync("zaterdag 07/02/2026 (weekend)");
        await Expect(totalen).ToContainTextAsync("Verlof 5 dagen");
        await app.ScreenshotAsync(pagina, "afwezigheden-1-periode");

        // Losse zaterdag en een bezette dag worden geweigerd
        await VoegToeAsync(pagina, "Ziekte", "2026-02-14", null);
        await Expect(fouten).ToContainTextAsync("het is weekend");
        await VoegToeAsync(pagina, "Ziekte", "2026-02-04", null);
        await Expect(fouten).ToContainTextAsync("woensdag 04/02/2026 (Verlof)");
        await Expect(rijen).ToHaveCountAsync(5);

        // Aanpassen: woensdag wordt ziekte
        var woensdag = rijen.Filter(new() { HasText = "04/02/2026" });
        await woensdag.GetByRole(AriaRole.Button, new() { Name = "Aanpassen" }).ClickAsync();
        await pagina.GetByRole(AriaRole.Combobox, new() { Name = "Soort" }).SelectOptionAsync(new SelectOptionValue { Label = "Ziekte" });
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Afwezigheid opslaan" }).ClickAsync();
        await Expect(woensdag).ToContainTextAsync("Ziekte");
        await Expect(totalen).ToContainTextAsync("Ziekte 1 dag");
        await Expect(totalen).ToContainTextAsync("Verlof 4 dagen");

        // Verwijderen na bevestiging: vrijdag 6 februari
        var vrijdag = rijen.Filter(new() { HasText = "06/02/2026" });
        await vrijdag.GetByRole(AriaRole.Button, new() { Name = "Verwijderen" }).ClickAsync();
        await vrijdag.GetByRole(AriaRole.Button, new() { Name = "Ja" }).ClickAsync();
        await Expect(rijen).ToHaveCountAsync(4);
        await Expect(totalen).ToContainTextAsync("Verlof 3 dagen");
        await app.ScreenshotAsync(pagina, "afwezigheden-2-lijst");

        // Jaaroverzicht: labels vervangen de klantregels; februari telt nog 16 werkdagen à 8:00
        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        var dinsdag = pagina.Locator("li.dag[data-datum='2026-02-03']");
        await Expect(dinsdag.Locator(".label-afwezigheid")).ToHaveTextAsync("Verlof");
        await Expect(dinsdag.Locator(".regel")).ToHaveCountAsync(0);
        await Expect(pagina.Locator("li.dag[data-datum='2026-02-04'] .label-afwezigheid")).ToHaveTextAsync("Ziek");
        await Expect(pagina.Locator("li.dag[data-datum='2026-02-06'] .regel")).ToHaveCountAsync(0); // niets geboekt
        await Expect(pagina.Locator(".maand[data-maand='2'] .maandtotaal")).ToHaveTextAsync("AC 0:00/128:00");
        await app.ScreenshotAsync(pagina, "afwezigheden-3-jaaroverzicht");

        // Registratiescherm: melding en registreren geweigerd
        await dinsdag.GetByRole(AriaRole.Link).ClickAsync();
        await Expect(pagina.Locator("p.melding.afwezigheid")).ToContainTextAsync("Verlof");
        await pagina.GetByLabel("Start", new() { Exact = true }).FillAsync("09:00");
        await pagina.GetByLabel("Stop", new() { Exact = true }).FillAsync("10:00");
        await pagina.GetByLabel("Omschrijving", new() { Exact = true }).FillAsync("Toch even");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Registratie toevoegen" }).ClickAsync();
        await Expect(fouten).ToContainTextAsync("hele dag afwezig");
        await Expect(pagina.Locator("table.registraties tbody tr")).ToHaveCountAsync(0);
    }

    private static async Task VoegToeAsync(IPage pagina, string soort, string van, string? tot)
    {
        await pagina.GetByRole(AriaRole.Combobox, new() { Name = "Soort" }).SelectOptionAsync(new SelectOptionValue { Label = soort });
        await pagina.GetByLabel("Van", new() { Exact = true }).FillAsync(van);
        // Een nieuwe van-datum zet tot gelijk; wacht daarop, anders overschrijft die render een ingevulde tot.
        await Expect(pagina.GetByLabel("Tot", new() { Exact = true })).ToHaveValueAsync(van);
        if (tot is not null)
            await pagina.GetByLabel("Tot", new() { Exact = true }).FillAsync(tot);
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Afwezigheid toevoegen" }).ClickAsync();
    }
}
