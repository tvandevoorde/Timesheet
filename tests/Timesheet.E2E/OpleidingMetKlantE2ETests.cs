using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

public sealed class OpleidingMetKlantE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Opleiding_met_klant_invoeren_aanpassen_en_in_het_jaaroverzicht_zien()
    {
        var pagina = await app.NieuwePaginaAsync();

        // Klant A met 40 u/week en klant B met 16 u/week, beide vanaf 01/01/2026
        await KlantMetRegelingAsync(pagina, "Acme", "A", "#d62728", "40");
        await KlantMetRegelingAsync(pagina, "Beta", "B", "#1f77b4", "16");

        // Afwezigheidsscherm: de klantkeuze verschijnt alleen bij soort Opleiding
        await AppFixture.OpenAsync(pagina, "/afwezigheden/2026");
        var soort = pagina.GetByRole(AriaRole.Combobox, new() { Name = "Soort" });
        var klant = pagina.GetByRole(AriaRole.Combobox, new() { Name = "Klant" });
        await Expect(klant).ToHaveCountAsync(0);
        await soort.SelectOptionAsync(new SelectOptionValue { Label = "Verlof" });
        await Expect(klant).ToHaveCountAsync(0);
        await soort.SelectOptionAsync(new SelectOptionValue { Label = "Opleiding" });
        await Expect(klant).ToBeVisibleAsync();
        await Expect(klant).ToHaveValueAsync("");
        await klant.SelectOptionAsync(new SelectOptionValue { Label = "A – Acme" });
        await pagina.GetByLabel("Van", new() { Exact = true }).FillAsync("2026-02-03");
        await Expect(pagina.GetByLabel("Tot", new() { Exact = true })).ToHaveValueAsync("2026-02-03");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Afwezigheid toevoegen" }).ClickAsync();

        var rijen = pagina.Locator("table.afwezigheden tbody tr");
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(rijen.First.Locator("td.klant")).ToHaveTextAsync("A");
        await Expect(klant).ToHaveCountAsync(0);

        // Een tweede opleiding in de voormiddag van woensdag, eerst voor B en daarna aangepast naar A
        await soort.SelectOptionAsync(new SelectOptionValue { Label = "Opleiding" });
        await klant.SelectOptionAsync(new SelectOptionValue { Label = "B – Beta" });
        await pagina.GetByLabel("Van", new() { Exact = true }).FillAsync("2026-02-04");
        await Expect(pagina.GetByLabel("Tot", new() { Exact = true })).ToHaveValueAsync("2026-02-04");
        await pagina.GetByRole(AriaRole.Combobox, new() { Name = "Deel" }).SelectOptionAsync(new SelectOptionValue { Label = "Voormiddag" });
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Afwezigheid toevoegen" }).ClickAsync();
        var woensdag = rijen.Filter(new() { HasText = "04/02/2026" });
        await Expect(woensdag.Locator("td.klant")).ToHaveTextAsync("B");

        await woensdag.GetByRole(AriaRole.Button, new() { Name = "Aanpassen" }).ClickAsync();
        await Expect(klant).ToHaveValueAsync(new System.Text.RegularExpressions.Regex(@"^\d+$"));
        await klant.SelectOptionAsync(new SelectOptionValue { Label = "A – Acme" });
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Afwezigheid opslaan" }).ClickAsync();
        await Expect(woensdag.Locator("td.klant")).ToHaveTextAsync("A");
        await Expect(pagina.Locator(".afwezigheid-totalen")).ToContainTextAsync("Opleiding 1,5 dagen");
        await app.ScreenshotAsync(pagina, "opleiding-met-klant-1-afwezigheden");

        // Jaaroverzicht: dinsdag toont Opl. met alleen de regel van A; woensdag alleen A, want voor B is niets geboekt
        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        var dinsdag = pagina.Locator("li.dag[data-datum='2026-02-03']");
        await Expect(dinsdag.Locator(".label-afwezigheid")).ToHaveTextAsync("Opl.");
        await Expect(dinsdag.Locator(".regel")).ToHaveTextAsync(["A 8:00/8:00"]);
        var woensdagCel = pagina.Locator("li.dag[data-datum='2026-02-04']");
        await Expect(woensdagCel.Locator(".label-afwezigheid")).ToHaveTextAsync("Opl. ½V");
        await Expect(woensdagCel.Locator(".regel")).ToHaveTextAsync(["A 4:00/8:00"]);
        // Februari: A 160:00 te presteren, 12:00 opleiding; B 64:00 − 3:12 − 1:36
        await Expect(pagina.Locator(".maand[data-maand='2'] .maandtotaal .regel")).ToHaveTextAsync(["A 12:00/160:00", "B 0:00/59:12"]);
        await app.ScreenshotAsync(pagina, "opleiding-met-klant-2-jaaroverzicht");

        // Klant A kan niet verwijderd worden zolang een opleiding naar haar verwijst
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        var gegevens = pagina.Locator("section.formulier").Filter(new() { Has = pagina.GetByRole(AriaRole.Heading, new() { Name = "Gegevens" }) });
        await gegevens.GetByRole(AriaRole.Button, new() { Name = "Verwijderen" }).ClickAsync();
        await gegevens.GetByRole(AriaRole.Button, new() { Name = "Ja, verwijderen" }).ClickAsync();
        await Expect(gegevens.Locator("ul.fouten")).ToContainTextAsync("2 afwezigheden (opleiding)");
        await Expect(pagina.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync("Acme");
    }

    private static async Task KlantMetRegelingAsync(IPage pagina, string naam, string code, string kleur, string weekuren)
    {
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, naam, code, kleur);
        await pagina.GetByRole(AriaRole.Link, new() { Name = naam }).ClickAsync();
        await pagina.GetByLabel("Geldig vanaf").FillAsync("2026-01-01");
        await pagina.GetByLabel("Weekuren").FillAsync(weekuren);
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
        await Expect(pagina.Locator("table.weekregelingen tbody tr")).ToHaveCountAsync(1);
    }
}
