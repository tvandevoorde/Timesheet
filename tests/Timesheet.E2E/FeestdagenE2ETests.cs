using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

public sealed class FeestdagenE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Feestdagen_beheren_en_in_het_jaaroverzicht_en_op_het_registratiescherm_zien()
    {
        var pagina = await app.NieuwePaginaAsync();
        var rijen = pagina.Locator("table.feestdagen tbody tr");

        // Het feestdagenscherm van 2026 toont de 10 wettelijke feestdagen, automatisch aangemaakt
        await AppFixture.OpenAsync(pagina, "/instellingen/feestdagen/2026");
        await Expect(pagina.Locator(".actief-jaar")).ToHaveTextAsync("2026");
        await Expect(rijen).ToHaveCountAsync(10);
        await Expect(rijen.First).ToContainTextAsync("01/01/2026");
        await Expect(rijen.First).ToContainTextAsync("Nieuwjaar");
        await Expect(rijen.Filter(new() { HasText = "Paasmaandag" })).ToContainTextAsync("06/04/2026");
        await app.ScreenshotAsync(pagina, "feestdagen-1-lijst-2026");

        // Jaarnavigatie: 2027 heeft Paasmaandag op 29/03
        await pagina.GetByRole(AriaRole.Link, new() { Name = "2027 ▶" }).ClickAsync();
        await Expect(pagina).ToHaveURLAsync(new Regex("/instellingen/feestdagen/2027$"));
        await Expect(rijen.Filter(new() { HasText = "Paasmaandag" })).ToContainTextAsync("29/03/2027");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "◀ 2026" }).ClickAsync();
        await Expect(pagina.Locator(".actief-jaar")).ToHaveTextAsync("2026");

        // Verwijderen na bevestiging; na herladen komt hij niet terug
        var wapenstilstand = rijen.Filter(new() { HasText = "Wapenstilstand" });
        await wapenstilstand.GetByRole(AriaRole.Button, new() { Name = "Verwijderen" }).ClickAsync();
        await wapenstilstand.GetByRole(AriaRole.Button, new() { Name = "Ja" }).ClickAsync();
        await Expect(rijen).ToHaveCountAsync(9);
        await AppFixture.OpenAsync(pagina, "/instellingen/feestdagen/2026");
        await Expect(rijen).ToHaveCountAsync(9);

        // Opnieuw toevoegen zet hem terug, zonder duplicaten
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Belgische feestdagen opnieuw toevoegen" }).ClickAsync();
        await Expect(rijen).ToHaveCountAsync(10);
        await Expect(pagina.Locator(".melding")).ToContainTextAsync("1 feestdag(en) toegevoegd");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Belgische feestdagen opnieuw toevoegen" }).ClickAsync();
        await Expect(pagina.Locator(".melding")).ToContainTextAsync("Er ontbraken geen Belgische feestdagen");
        await Expect(rijen).ToHaveCountAsync(10);

        // Klant met 40 u/week en een registratie op dinsdag 10/03/2026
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

        await AppFixture.OpenAsync(pagina, "/registraties/2026-03-10");
        await Expect(pagina.Locator(".melding.feestdag")).ToHaveCountAsync(0);
        await pagina.GetByLabel("Start", new() { Exact = true }).FillAsync("09:00");
        await pagina.GetByLabel("Stop", new() { Exact = true }).FillAsync("12:00");
        await pagina.GetByLabel("Omschrijving", new() { Exact = true }).FillAsync("Analyse");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Registratie toevoegen" }).ClickAsync();
        await Expect(pagina.Locator("table.registraties tbody tr")).ToHaveCountAsync(1);
        await Expect(pagina.Locator(".dagtotaal .regel")).ToHaveTextAsync("AC 3:00/8:00");

        // Feestdag toevoegen op die dag: waarschuwing met de registratie
        await AppFixture.OpenAsync(pagina, "/instellingen/feestdagen/2026");
        await pagina.GetByLabel("Datum", new() { Exact = true }).FillAsync("2026-03-10");
        await pagina.GetByLabel("Naam", new() { Exact = true }).FillAsync("Vervangdag");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Feestdag toevoegen" }).ClickAsync();
        await Expect(rijen).ToHaveCountAsync(11);
        await Expect(pagina.Locator("ul.waarschuwingen")).ToContainTextAsync("Op 10/03/2026 staan al registraties: AC 09:00–12:00 Analyse.");
        await app.ScreenshotAsync(pagina, "feestdagen-2-waarschuwing");

        // Dubbele datum wordt geweigerd
        await pagina.GetByLabel("Datum", new() { Exact = true }).FillAsync("2026-07-21");
        await pagina.GetByLabel("Naam", new() { Exact = true }).FillAsync("Nog een feest");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Feestdag toevoegen" }).ClickAsync();
        await Expect(pagina.Locator("ul.fouten")).ToContainTextAsync("Op 21/07/2026 staat al een feestdag: Nationale feestdag.");
        await Expect(rijen).ToHaveCountAsync(11);

        // Aanpassen: hernoemen
        var vervangdag = rijen.Filter(new() { HasText = "Vervangdag" });
        await vervangdag.GetByRole(AriaRole.Button, new() { Name = "Aanpassen" }).ClickAsync();
        await Expect(pagina.GetByLabel("Naam", new() { Exact = true })).ToHaveValueAsync("Vervangdag");
        await pagina.GetByLabel("Naam", new() { Exact = true }).FillAsync("Brugdag");
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Feestdag opslaan" }).ClickAsync();
        await Expect(rijen.Filter(new() { HasText = "Brugdag" })).ToContainTextAsync("10/03/2026");
        await Expect(rijen).ToHaveCountAsync(11);

        // Jaaroverzicht: grijs label met de naam als tooltip, 0 te presteren met behoud van de gepresteerde uren
        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        var brugdag = pagina.Locator("li.dag[data-datum='2026-03-10']");
        await Expect(brugdag.Locator(".label-feestdag")).ToHaveTextAsync("Feestdag");
        await Expect(brugdag.Locator(".label-feestdag")).ToHaveAttributeAsync("title", "Brugdag");
        await Expect(brugdag.Locator(".regel")).ToHaveTextAsync("AC 3:00/0:00");
        var nationaleFeestdag = pagina.Locator("li.dag[data-datum='2026-07-21']");
        await Expect(nationaleFeestdag.Locator(".label-feestdag")).ToHaveAttributeAsync("title", "Nationale feestdag");
        await Expect(nationaleFeestdag.Locator(".regel")).ToHaveCountAsync(0);
        await Expect(pagina.Locator("li.dag[data-datum='2026-07-22'] .regel")).ToHaveCountAsync(0); // niets geboekt
        // Maart: 22 weekdagen, één feestdag → 21 × 8:00
        await Expect(pagina.Locator(".maand[data-maand='3'] .maandtotaal")).ToHaveTextAsync("AC 3:00/168:00");
        await app.ScreenshotAsync(pagina, "feestdagen-3-jaaroverzicht");

        // Registratiescherm meldt de feestdag
        await brugdag.GetByRole(AriaRole.Link).ClickAsync();
        await Expect(pagina).ToHaveURLAsync(new Regex("/registraties/2026-03-10$"));
        await Expect(pagina.Locator(".melding.feestdag")).ToContainTextAsync("Brugdag");
        await Expect(pagina.Locator(".dagtotaal .regel")).ToHaveTextAsync("AC 3:00/0:00");
        await app.ScreenshotAsync(pagina, "feestdagen-4-registraties");
    }

    [Fact]
    public async Task Jaarnavigatie_van_de_feestdagen_blijft_binnen_de_geldige_jaren()
    {
        var pagina = await app.NieuwePaginaAsync();
        var rijen = pagina.Locator("table.feestdagen tbody tr");
        var jaarlinks = pagina.Locator(".jaarnavigatie a");

        // Het laatste geldige jaar werkt, maar heeft geen volgend jaar
        await AppFixture.OpenAsync(pagina, "/instellingen/feestdagen/9999");
        await Expect(rijen).ToHaveCountAsync(10);
        await Expect(jaarlinks).ToHaveTextAsync(["◀ 9998"]);

        // Het eerste geldige jaar werkt, maar heeft geen vorig jaar
        await AppFixture.OpenAsync(pagina, "/instellingen/feestdagen/1");
        await Expect(rijen).ToHaveCountAsync(10);
        await Expect(jaarlinks).ToHaveTextAsync(["2 ▶"]);

        // Een ongeldig jaar meldt dat, en linkt niet verder naar nog een ongeldig jaar
        await AppFixture.OpenAsync(pagina, "/instellingen/feestdagen/10000");
        await Expect(pagina.Locator(".lege-toestand")).ToContainTextAsync("10000 is geen geldig jaar.");
        await Expect(jaarlinks).ToHaveTextAsync(["◀ 9999"]);
    }
}
