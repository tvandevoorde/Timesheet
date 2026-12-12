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
}
