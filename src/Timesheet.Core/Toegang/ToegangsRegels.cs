namespace Timesheet.Core.Toegang;

/// <summary>De instellingen die bepalen hoe je aanmeldt, zoals de app ze bij het opstarten leest.</summary>
/// <param name="TestLogin">Aanmelden zonder Google, alleen voor de end-to-end tests.</param>
public record ToegangsConfiguratie(
    bool IsDevelopment, bool TestLogin, string? GoogleClientId, string? GoogleClientSecret, IReadOnlyList<string> ToegelatenEmails)
{
    public bool HeeftGoogle => !string.IsNullOrWhiteSpace(GoogleClientId) && !string.IsNullOrWhiteSpace(GoogleClientSecret);
}

/// <summary>Wie binnen mag: alleen de toegelaten e-mailadressen; elk adres is een eigen <b>Gebruiker</b> met eigen gegevens.</summary>
public static class ToegangsRegels
{
    public static bool IsToegelaten(string? email, IEnumerable<string> toegelaten)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;
        var gezocht = email.Trim();
        return toegelaten.Any(t => string.Equals(t.Trim(), gezocht, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>De fouten in de configuratie; met fouten mag de app niet starten.</summary>
    public static IReadOnlyList<string> Valideer(ToegangsConfiguratie configuratie)
    {
        var fouten = new List<string>();
        if (configuratie.TestLogin && !configuratie.IsDevelopment)
            fouten.Add("De test-login (Authenticatie:TestLogin) mag alleen in de Development-omgeving aan staan.");
        if (!configuratie.IsDevelopment && !configuratie.HeeftGoogle)
            fouten.Add("Stel Authenticatie:Google:ClientId en Authenticatie:Google:ClientSecret in om met Google aan te melden.");
        if (configuratie.IsDevelopment && !configuratie.HeeftGoogle && !configuratie.TestLogin)
            fouten.Add("Stel Google in (Authenticatie:Google) of zet de test-login aan; anders kan niemand aanmelden.");
        if (!configuratie.ToegelatenEmails.Any(e => !string.IsNullOrWhiteSpace(e)))
            fouten.Add("Geef minstens één toegelaten e-mailadres op (Authenticatie:ToegelatenEmails).");
        return fouten;
    }
}
