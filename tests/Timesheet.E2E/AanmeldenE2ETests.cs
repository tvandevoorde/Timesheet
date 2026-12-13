using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Timesheet.E2E;

/// <summary>Alleen het toegelaten e-mailadres komt binnen; /health is publiek.</summary>
public sealed class AanmeldenE2ETests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Zonder_aanmelding_kom_je_op_de_aanmeldpagina_en_daarna_terug_waar_je_heen_wou()
    {
        var pagina = await app.NieuwePaginaAsync(aangemeld: false);

        await pagina.GotoAsync("/afwezigheden");
        await Expect(pagina).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/aanmelden"));
        await Expect(pagina.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Aanmelden");
        await Expect(pagina.Locator("nav.menubalk")).Not.ToContainTextAsync("Registraties");
        await app.ScreenshotAsync(pagina, "aanmelden-1-pagina");

        await pagina.GotoAsync("/aanmelden/test?email=" + Uri.EscapeDataString(AppFixture.ToegelatenEmail) + "&returnUrl=%2Fafwezigheden");
        await pagina.Locator("main[data-interactief='ja']").WaitForAsync();
        await Expect(pagina).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/afwezigheden$"));
        await Expect(pagina.Locator(".aangemeld")).ToContainTextAsync(AppFixture.ToegelatenEmail);
    }

    [Fact]
    public async Task Een_niet_toegelaten_account_krijgt_geen_toegang()
    {
        var pagina = await app.NieuwePaginaAsync(aangemeld: false);

        await AppFixture.TestAanmeldenAsync(pagina, "indringer@voorbeeld.be");

        await Expect(pagina).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/geen-toegang"));
        await Expect(pagina.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Geen toegang");
        await pagina.GotoAsync("/");
        await Expect(pagina).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/aanmelden"));
    }

    [Fact]
    public async Task Afmelden_beeindigt_de_sessie()
    {
        var pagina = await app.NieuwePaginaAsync();
        await AppFixture.OpenAsync(pagina, "/");
        await Expect(pagina.Locator(".aangemeld")).ToContainTextAsync(AppFixture.ToegelatenEmail);

        await pagina.GetByRole(AriaRole.Button, new() { Name = "Afmelden" }).ClickAsync();

        await Expect(pagina).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/aanmelden"));
        await pagina.GotoAsync("/registraties");
        await Expect(pagina).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/aanmelden"));
    }

    [Fact]
    public async Task Health_is_publiek_bereikbaar()
    {
        var pagina = await app.NieuwePaginaAsync(aangemeld: false);

        var antwoord = await pagina.APIRequest.GetAsync("/health");

        Assert.Equal(200, antwoord.Status);
        using var json = System.Text.Json.JsonDocument.Parse(await antwoord.TextAsync());
        Assert.Equal("Healthy", json.RootElement.GetProperty("status").GetString());
        Assert.Equal("dev", json.RootElement.GetProperty("versie").GetString());
    }

    [Fact]
    public async Task Zonder_ingestelde_versie_toont_de_menubalk_dev()
    {
        var pagina = await app.NieuwePaginaAsync(aangemeld: false);

        await pagina.GotoAsync("/aanmelden");

        await Expect(pagina.Locator("nav.menubalk .versie")).ToHaveTextAsync("dev");
    }
}
