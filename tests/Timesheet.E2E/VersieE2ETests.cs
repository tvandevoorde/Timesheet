using System.Text.Json;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

/// <summary>Een app met een ingestelde versie, zoals na een publicatie.</summary>
public sealed class AppMetVersieFixture : AppFixture
{
    public const string IngesteldeVersie = "v42 (a1b2c3d)";

    protected override string? Versie => IngesteldeVersie;
}

/// <summary>De versie staat onderaan de menubalk, ook zonder aanmelding, en in /health.</summary>
public sealed class VersieE2ETests(AppMetVersieFixture app) : IClassFixture<AppMetVersieFixture>
{
    [Fact]
    public async Task De_menubalk_toont_de_ingestelde_versie()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/");

        await Expect(pagina.Locator("nav.menubalk .versie")).ToHaveTextAsync(AppMetVersieFixture.IngesteldeVersie);
        await app.ScreenshotAsync(pagina, "versie-1-menubalk");
    }

    [Fact]
    public async Task De_versie_staat_ook_op_de_aanmeldpagina_en_op_geen_toegang()
    {
        var pagina = await app.NieuwePaginaAsync(aangemeld: false);

        await pagina.GotoAsync("/aanmelden");
        await Expect(pagina.Locator("nav.menubalk .versie")).ToHaveTextAsync(AppMetVersieFixture.IngesteldeVersie);

        await pagina.GotoAsync("/geen-toegang");
        await Expect(pagina.Locator("nav.menubalk .versie")).ToHaveTextAsync(AppMetVersieFixture.IngesteldeVersie);
    }

    [Fact]
    public async Task Health_geeft_zonder_aanmelding_de_versie_in_JSON()
    {
        var pagina = await app.NieuwePaginaAsync(aangemeld: false);

        var antwoord = await pagina.APIRequest.GetAsync("/health");

        Assert.Equal(200, antwoord.Status);
        Assert.StartsWith("application/json", antwoord.Headers["content-type"]);
        using var json = JsonDocument.Parse(await antwoord.TextAsync());
        Assert.Equal("Healthy", json.RootElement.GetProperty("status").GetString());
        Assert.Equal(AppMetVersieFixture.IngesteldeVersie, json.RootElement.GetProperty("versie").GetString());
    }
}
