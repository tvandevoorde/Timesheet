using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

public sealed class ProjectenE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Projecten_beheren_en_klant_met_projecten_niet_verwijderen()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, "Beta", "BE", "#9467bd");
        await pagina.GetByRole(AriaRole.Link, new() { Name = "Beta" }).ClickAsync();

        var projecten = pagina.Locator("table.projecten tbody tr");
        var fouten = pagina.Locator("ul.fouten");
        await Expect(pagina.GetByText("Deze klant heeft nog geen projecten.")).ToBeVisibleAsync();

        // Toevoegen; dubbele naam geweigerd. Na elke toevoeging wachten tot de server
        // het formulier geleegd heeft, anders wist die render de volgende invoer.
        await VoegProjectToeAsync(pagina, "Website");
        await Expect(projecten).ToHaveCountAsync(1);
        await VoegProjectToeAsync(pagina, "Onderhoud");
        await Expect(projecten).ToHaveCountAsync(2);
        await VoegProjectToeAsync(pagina, "website");
        await Expect(fouten).ToContainTextAsync("Deze klant heeft al een project 'website'.");
        await Expect(projecten).ToHaveCountAsync(2);

        // Hernoemen
        var website = projecten.Filter(new() { HasText = "Website" });
        await website.GetByRole(AriaRole.Button, new() { Name = "Hernoemen" }).ClickAsync();
        await pagina.GetByLabel("Nieuwe projectnaam").FillAsync("Webshop");
        await pagina.Locator("table.projecten").GetByRole(AriaRole.Button, new() { Name = "Opslaan" }).ClickAsync();
        await Expect(projecten.Filter(new() { HasText = "Webshop" })).ToHaveCountAsync(1);

        // Archiveren: verdwijnt, verschijnt met filter
        var webshop = projecten.Filter(new() { HasText = "Webshop" });
        await webshop.GetByRole(AriaRole.Button, new() { Name = "Archiveren" }).ClickAsync();
        await Expect(projecten).ToHaveCountAsync(1);
        await pagina.Locator("section", new() { HasText = "Projecten" }).GetByLabel("Toon gearchiveerde").CheckAsync();
        await Expect(projecten).ToHaveCountAsync(2);
        await Expect(projecten.Filter(new() { HasText = "Webshop" })).ToContainTextAsync("Gearchiveerd");
        await app.ScreenshotAsync(pagina, "projecten-1-beheer");

        // Klant met projecten verwijderen wordt geweigerd
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Verwijderen", Exact = true }).First.ClickAsync();
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Ja, verwijderen" }).ClickAsync();
        await Expect(fouten).ToContainTextAsync("Deze klant heeft nog 2 project(en) en kan niet verwijderd worden.");
        await app.ScreenshotAsync(pagina, "projecten-2-verwijderen-geweigerd");

        // Project verwijderen na bevestiging
        var onderhoud = projecten.Filter(new() { HasText = "Onderhoud" });
        await onderhoud.GetByRole(AriaRole.Button, new() { Name = "Verwijderen" }).ClickAsync();
        await onderhoud.GetByRole(AriaRole.Button, new() { Name = "Ja" }).ClickAsync();
        await Expect(projecten).ToHaveCountAsync(1);
    }

    private static async Task VoegProjectToeAsync(IPage pagina, string naam)
    {
        await pagina.GetByLabel("Nieuw project").FillAsync(naam);
        await pagina.GetByRole(AriaRole.Button, new() { Name = "Toevoegen", Exact = true }).ClickAsync();
    }
}
