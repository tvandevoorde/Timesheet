using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

/// <summary>Opmaak van het jaaroverzicht; een eigen klasse zodat het een eigen databank heeft.</summary>
public sealed class JaarrasterE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    private const int VensterHoogte = 1400;

    [Fact]
    public async Task Het_jaarraster_vult_de_hoogte_van_het_venster()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, "Hoog", "HO", "#2ca02c");
        await Expect(pagina.GetByRole(Microsoft.Playwright.AriaRole.Link, new() { Name = "Hoog" })).ToBeVisibleAsync();

        await pagina.SetViewportSizeAsync(1600, VensterHoogte);
        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        await Expect(pagina.Locator(".maand")).ToHaveCountAsync(12);

        // Het raster eindigt onderaan het venster (op de padding van de pagina na), zonder verticale scrollbalk
        var raster = (await pagina.Locator(".jaarraster").BoundingBoxAsync())!;
        Assert.InRange(raster.Y + raster.Height, VensterHoogte - 40, VensterHoogte);
        Assert.False(await pagina.EvaluateAsync<bool>("document.documentElement.scrollHeight > window.innerHeight"));

        // Dag n staat in elke maand op dezelfde hoogte, ook in februari met 28 dagen
        var januari28 = (await JaaroverzichtE2ETests.Dag(pagina, "2026-01-28").BoundingBoxAsync())!;
        var februari28 = (await JaaroverzichtE2ETests.Dag(pagina, "2026-02-28").BoundingBoxAsync())!;
        Assert.Equal(januari28.Y, februari28.Y, 1.0);
        await app.ScreenshotAsync(pagina, "jaaroverzicht-3-volle-hoogte");
    }

    [Fact]
    public async Task Het_maandtotaal_staat_er_altijd_en_de_rijen_lopen_gelijk_zoals_in_een_spreadsheet()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/instellingen/klanten");
        await KlantenE2ETests.VulKlantInAsync(pagina, "Gelijk", "GL", "#d62728");
        await pagina.GetByRole(Microsoft.Playwright.AriaRole.Link, new() { Name = "Gelijk" }).ClickAsync();
        await pagina.GetByLabel("Geldig vanaf").FillAsync("2026-07-01");
        await pagina.GetByLabel("Weekuren").FillAsync("40");
        await pagina.GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Regeling toevoegen" }).ClickAsync();
        await Expect(pagina.Locator("table.weekregelingen tbody tr")).ToHaveCountAsync(1);

        await AppFixture.OpenAsync(pagina, "/jaar/2026");
        var januari = pagina.Locator(".maand[data-maand='1'] .maandtotaal");
        var juli = pagina.Locator(".maand[data-maand='7'] .maandtotaal");

        // Zonder gegevens staat het totaalvak er toch, met een duidelijke vermelding
        await Expect(januari).ToBeVisibleAsync();
        await Expect(januari).ToHaveTextAsync("Geen uren");
        await Expect(juli).ToContainTextAsync("GL 0:00/");

        // Totaalvakken en dagen staan in elke maand op dezelfde hoogte
        var totaalJanuari = (await januari.BoundingBoxAsync())!;
        var totaalJuli = (await juli.BoundingBoxAsync())!;
        Assert.Equal(totaalJuli.Y, totaalJanuari.Y, 1.0);
        Assert.Equal(totaalJuli.Height, totaalJanuari.Height, 1.0);
        var dag15Januari = (await JaaroverzichtE2ETests.Dag(pagina, "2026-01-15").BoundingBoxAsync())!;
        var dag15Juli = (await JaaroverzichtE2ETests.Dag(pagina, "2026-07-15").BoundingBoxAsync())!;
        Assert.Equal(dag15Juli.Y, dag15Januari.Y, 1.0);
        await app.ScreenshotAsync(pagina, "jaaroverzicht-4-gelijke-rijen");
    }
}
