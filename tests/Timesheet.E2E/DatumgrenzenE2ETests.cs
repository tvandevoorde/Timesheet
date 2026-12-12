using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

/// <summary>Het jaaroverzicht en het registratiescherm aan de randen van de geldige datums (01/01/0001 t.e.m. 31/12/9999).</summary>
public sealed class DatumgrenzenE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Jaarnavigatie_van_het_jaaroverzicht_blijft_binnen_de_geldige_jaren()
    {
        var pagina = await app.NieuwePaginaAsync();
        var jaarlinks = pagina.Locator(".jaarnavigatie a");

        // Het laatste geldige jaar werkt, maar heeft geen volgend jaar
        await AppFixture.OpenAsync(pagina, "/jaar/9999");
        await Expect(pagina.Locator(".lege-toestand")).ToContainTextAsync("Er zijn nog geen klanten.");
        await Expect(jaarlinks).ToHaveTextAsync(["◀ 9998"]);

        // Het eerste geldige jaar werkt, maar heeft geen vorig jaar
        await AppFixture.OpenAsync(pagina, "/jaar/1");
        await Expect(pagina.Locator(".lege-toestand")).ToContainTextAsync("Er zijn nog geen klanten.");
        await Expect(jaarlinks).ToHaveTextAsync(["2 ▶"]);

        // Een ongeldig jaar meldt dat, en linkt alleen naar een geldig jaar
        await AppFixture.OpenAsync(pagina, "/jaar/0");
        await Expect(pagina.Locator(".lege-toestand")).ToContainTextAsync("0 is geen geldig jaar.");
        await Expect(jaarlinks).ToHaveTextAsync(["1 ▶"]);
        await AppFixture.OpenAsync(pagina, "/jaar/10000");
        await Expect(pagina.Locator(".lege-toestand")).ToContainTextAsync("10000 is geen geldig jaar.");
        await Expect(jaarlinks).ToHaveTextAsync(["◀ 9999"]);
        await app.ScreenshotAsync(pagina, "datumgrenzen-1-ongeldig-jaar");
    }

    [Fact]
    public async Task Dagnavigatie_van_de_registraties_blijft_binnen_de_geldige_dagen()
    {
        var pagina = await app.NieuwePaginaAsync();
        var daglinks = pagina.Locator(".dagnavigatie a");

        await AppFixture.OpenAsync(pagina, "/registraties/9999-12-31");
        await Expect(pagina.Locator(".actieve-dag")).ToHaveTextAsync("vrijdag 31 december 9999");
        await Expect(pagina.GetByText("Er zijn nog geen registraties op deze dag.")).ToBeVisibleAsync();
        await Expect(daglinks).ToHaveTextAsync(["◀ Vorige dag"]);
        await app.ScreenshotAsync(pagina, "datumgrenzen-2-laatste-dag");

        await AppFixture.OpenAsync(pagina, "/registraties/0001-01-01");
        await Expect(pagina.Locator(".actieve-dag")).ToHaveTextAsync("maandag 1 januari 0001");
        await Expect(pagina.GetByText("Er zijn nog geen registraties op deze dag.")).ToBeVisibleAsync();
        await Expect(daglinks).ToHaveTextAsync(["Volgende dag ▶"]);
    }
}
