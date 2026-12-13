using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Playwright;

namespace Timesheet.E2E;

/// <summary>
/// Start de echte Timesheet-webapp op een vrije poort met een lege, tijdelijke databank,
/// en een headless Chromium via Playwright. Eén instantie per testklasse (IClassFixture), zodat scenario's elkaars gegevens niet zien.
/// </summary>
public class AppFixture : IAsyncLifetime
{
    /// <summary>
    /// De versie die de app toont (via <c>Timesheet:Versie</c>). Null: geen ingestelde versie, zoals bij een lokale build.
    /// </summary>
    protected virtual string? Versie => null;

    private Process? _app;
    private IPlaywright? _playwright;
    private readonly string _werkmap = Path.Combine(Path.GetTempPath(), "timesheet-e2e-" + Guid.NewGuid().ToString("N"));

    /// <summary>Het e-mailadres waarmee de tests standaard aanmelden.</summary>
    public const string ToegelatenEmail = "e2e@timesheet.test";

    /// <summary>Een tweede toegelaten adres: een andere <b>Gebruiker</b>, met een eigen, afgescheiden timesheet.</summary>
    public const string TweedeToegelatenEmail = "e2e-b@timesheet.test";

    public string BasisUrl { get; private set; } = "";
    public IBrowser Browser { get; private set; } = null!;
    public string ScreenshotMap { get; } =
        Environment.GetEnvironmentVariable("TIMESHEET_E2E_SCREENSHOTS") ?? Path.Combine(Path.GetTempPath(), "timesheet-e2e-screenshots");

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_werkmap);
        Directory.CreateDirectory(ScreenshotMap);
        var poort = VrijePoort();
        BasisUrl = $"http://127.0.0.1:{poort}";

        var start = new ProcessStartInfo("dotnet", ["run", "--no-build", "--no-launch-profile", "--project", WebProjectPad()])
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["ASPNETCORE_URLS"] = BasisUrl;
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["Timesheet__DatabankPad"] = Path.Combine(_werkmap, "timesheet.db");
        // Aanmelden zonder Google: alleen in Development en alleen met deze expliciete instelling.
        start.Environment["Authenticatie__TestLogin"] = "true";
        start.Environment["Authenticatie__ToegelatenEmails__0"] = ToegelatenEmail;
        start.Environment["Authenticatie__ToegelatenEmails__1"] = TweedeToegelatenEmail;
        if (Versie is not null)
            start.Environment["Timesheet__Versie"] = Versie;

        _app = Process.Start(start) ?? throw new InvalidOperationException("Kon de webapp niet starten.");
        _app.BeginOutputReadLine();
        _app.BeginErrorReadLine();
        await WachtTotBereikbaarAsync();

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new() { Headless = true });
    }

    /// <summary>Een nieuwe browsersessie, standaard al aangemeld met het toegelaten e-mailadres.</summary>
    public Task<IPage> NieuwePaginaAsync(bool aangemeld = true) => NieuwePaginaAsync(aangemeld ? ToegelatenEmail : null);

    /// <summary>Een nieuwe browsersessie (eigen cookies), aangemeld met dit e-mailadres, of niet aangemeld bij null.</summary>
    public async Task<IPage> NieuwePaginaAsync(string? email)
    {
        var context = await Browser.NewContextAsync(new() { BaseURL = BasisUrl, Locale = "nl-BE" });
        var pagina = await context.NewPageAsync();
        if (email is not null)
            await TestAanmeldenAsync(pagina, email);
        return pagina;
    }

    /// <summary>Meldt aan via de test-login, zonder Google.</summary>
    public static async Task TestAanmeldenAsync(IPage pagina, string email) =>
        await pagina.GotoAsync("/aanmelden/test?email=" + Uri.EscapeDataString(email));

    public Task ScreenshotAsync(IPage pagina, string naam) =>
        pagina.ScreenshotAsync(new() { Path = Path.Combine(ScreenshotMap, naam + ".png"), FullPage = true });

    /// <summary>Navigeert en wacht tot Blazor de pagina interactief gemaakt heeft.</summary>
    public static async Task OpenAsync(IPage pagina, string pad)
    {
        await pagina.GotoAsync(pad);
        await pagina.Locator("main[data-interactief='ja']").WaitForAsync();
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
            await Browser.DisposeAsync();
        _playwright?.Dispose();
        if (_app is { HasExited: false })
        {
            _app.Kill(entireProcessTree: true);
            await _app.WaitForExitAsync();
        }
        _app?.Dispose();
        try
        {
            Directory.Delete(_werkmap, recursive: true);
        }
        catch (IOException)
        {
            // Databankbestand nog even vergrendeld; het blijft dan in de tijdelijke map staan.
        }
    }

    private async Task WachtTotBereikbaarAsync()
    {
        using var http = new HttpClient();
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            if (_app!.HasExited)
                throw new InvalidOperationException($"De webapp stopte met exitcode {_app.ExitCode}.");
            try
            {
                var antwoord = await http.GetAsync(BasisUrl + "/health");
                if (antwoord.StatusCode == HttpStatusCode.OK)
                    return;
            }
            catch (HttpRequestException)
            {
            }
            await Task.Delay(250);
        }
        throw new TimeoutException("De webapp werd niet bereikbaar binnen 60 seconden.");
    }

    private static int VrijePoort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string WebProjectPad()
    {
        var map = new DirectoryInfo(AppContext.BaseDirectory);
        while (map is not null && !File.Exists(Path.Combine(map.FullName, "Timesheet.slnx")))
            map = map.Parent;
        if (map is null)
            throw new InvalidOperationException("Kon de root van de oplossing (Timesheet.slnx) niet vinden.");
        return Path.Combine(map.FullName, "src", "Timesheet.Web");
    }
}
