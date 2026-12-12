using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

public sealed class DaghelftenE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Halve_dag_afwezig_registreren_in_de_andere_daghelft_en_de_daghelftgrens_instellen()
    {
        var pagina = await app.NieuwePaginaAsync();

        // Klant met 38 u/week (7:36 per dag) vanaf 01/01/2026 en één project
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, "Acme", "AC", "#d62728");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Acme" }).ClickAsync();
        await pagina.GetByLabel("Geldig vanaf").FillAsync("2026-01-01");
        await pagina.GetByLabel("Weekuren").FillAsync("38");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
        await Expect(pagina.Locator("table.weekregelingen tbody tr")).ToHaveCountAsync(1);
        await pagina.GetByLabel("Nieuw project").FillAsync("Algemeen");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Toevoegen", Exact = true }).ClickAsync();
        await Expect(pagina.Locator("table.projecten tbody tr")).ToHaveCountAsync(1);

        // Afwezigheidsscherm: een daghelft kan alleen bij één dag
        await AppFixture.OpenAsync(pagina, "/afwezigheden/2026");
        var deel = pagina.GetByRole(AriaRole.Combobox, new() { Name = "Deel" });
        await Expect(deel).ToHaveValueAsync("HeleDag");
        await pagina.GetByRole(AriaRole.Combobox, new() { Name = "Soort" }).SelectOptionAsync(new SelectOptionValue { Label = "Verlof" });
        await pagina.GetByLabel("Van", new() { Exact = true }).FillAsync("2026-02-03");
        await Expect(pagina.GetByLabel("Tot", new() { Exact = true })).ToHaveValueAsync("2026-02-03");
        await pagina.GetByLabel("Tot", new() { Exact = true }).FillAsync("2026-02-04");
        await Expect(deel.Locator("option", new() { HasText = "Voormiddag" })).ToBeDisabledAsync();
        await pagina.GetByLabel("Tot", new() { Exact = true }).FillAsync("2026-02-03");
        await Expect(deel.Locator("option", new() { HasText = "Voormiddag" })).ToBeEnabledAsync();
        await deel.SelectOptionAsync(new SelectOptionValue { Label = "Voormiddag" });
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Afwezigheid toevoegen" }).ClickAsync();

        var rijen = pagina.Locator("table.afwezigheden tbody tr");
        await Expect(rijen).ToHaveCountAsync(1);
        await Expect(rijen.First).ToContainTextAsync("Voormiddag");
        await Expect(pagina.Locator(".afwezigheid-totalen")).ToContainTextAsync("Verlof 0,5 dagen");
        await app.ScreenshotAsync(pagina, "daghelften-1-afwezigheden");

        // Registratiescherm: melding, registratie in de voormiddag geweigerd, in de namiddag toegestaan
        await AppFixture.OpenAsync(pagina, "/registraties/2026-02-03");
        await Expect(pagina.Locator("p.melding.afwezigheid")).ToContainTextAsync("in de voormiddag afwezig");
        var fouten = pagina.Locator("ul.fouten");
        await RegistreerAsync(pagina, "11:00", "13:00", "Te vroeg");
        await Expect(fouten).ToContainTextAsync("om of na 12:00 starten");
        await RegistreerAsync(pagina, "13:00", "17:00", "Namiddag");
        await Expect(pagina.Locator("table.registraties tbody tr")).ToHaveCountAsync(1);
        await Expect(pagina.Locator(".dagtotaal .regel")).ToHaveTextAsync("AC 4:00/3:48");
        await app.ScreenshotAsync(pagina, "daghelften-2-registraties");

        // Jaaroverzicht: de klantregel blijft staan naast het label met ½V
        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        var dinsdag = pagina.Locator("li.dag[data-datum='2026-02-03']");
        await Expect(dinsdag.Locator(".label-afwezigheid")).ToHaveTextAsync("Verlof ½V");
        await Expect(dinsdag.Locator(".regel")).ToHaveTextAsync("AC 4:00/3:48");
        await app.ScreenshotAsync(pagina, "daghelften-3-jaaroverzicht");

        // Een namiddag erbij wordt geweigerd zolang de registratie in de namiddag staat
        await AppFixture.OpenAsync(pagina, "/afwezigheden/2026");
        await pagina.GetByRole(AriaRole.Combobox, new() { Name = "Soort" }).SelectOptionAsync(new SelectOptionValue { Label = "Ziekte" });
        await pagina.GetByLabel("Van", new() { Exact = true }).FillAsync("2026-02-03");
        await Expect(pagina.GetByLabel("Tot", new() { Exact = true })).ToHaveValueAsync("2026-02-03");
        await deel.SelectOptionAsync(new SelectOptionValue { Label = "Namiddag" });
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Afwezigheid toevoegen" }).ClickAsync();
        await Expect(fouten).ToContainTextAsync("AC 13:00–17:00 Namiddag");
        await Expect(rijen).ToHaveCountAsync(1);

        // Instellingen → Algemeen: daghelftgrens naar 12:30
        await AppFixture.OpenAsync(pagina, "/instellingen/algemeen");
        var grens = pagina.GetByLabel("Daghelftgrens");
        await Expect(grens).ToHaveValueAsync("12:00");
        await grens.FillAsync("12:30");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Opslaan" }).ClickAsync();
        await Expect(pagina.Locator("p.melding")).ToHaveTextAsync("De daghelftgrens staat op 12:30.");
        await app.ScreenshotAsync(pagina, "daghelften-4-instellingen");
        await AppFixture.OpenAsync(pagina, "/instellingen/algemeen");
        await Expect(grens).ToHaveValueAsync("12:30");

        // De nieuwe grens geldt voor nieuwe registraties
        await AppFixture.OpenAsync(pagina, "/registraties/2026-02-03");
        await Expect(pagina.Locator("p.melding.afwezigheid")).ToContainTextAsync("om of na 12:30 starten");
        await RegistreerAsync(pagina, "12:00", "12:30", "Over de nieuwe grens");
        await Expect(fouten).ToContainTextAsync("om of na 12:30 starten");
        await Expect(pagina.Locator("table.registraties tbody tr")).ToHaveCountAsync(1);
    }

    private static async Task RegistreerAsync(IPage pagina, string start, string stop, string omschrijving)
    {
        await pagina.GetByLabel("Start", new() { Exact = true }).FillAsync(start);
        await pagina.GetByLabel("Stop", new() { Exact = true }).FillAsync(stop);
        await pagina.GetByLabel("Omschrijving", new() { Exact = true }).FillAsync(omschrijving);
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Registratie toevoegen" }).ClickAsync();
    }
}
