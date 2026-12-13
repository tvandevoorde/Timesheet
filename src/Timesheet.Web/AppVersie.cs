using System.Reflection;

namespace Timesheet.Web;

/// <summary>
/// De versie van de app, bv. <c>v42 (a1b2c3d)</c>, één keer gelezen bij het opstarten.
/// De workflow Publiceren zet ze als informational version van de assembly; lokaal en in tests is ze <c>dev</c>.
/// <c>Timesheet:Versie</c> in de configuratie gaat voor (gebruikt door de end-to-end tests).
/// </summary>
public sealed record AppVersie(string Tekst)
{
    public const string Lokaal = "dev";

    public static AppVersie Lees(IConfiguration configuratie)
    {
        var ingesteld = configuratie["Timesheet:Versie"];
        if (!string.IsNullOrWhiteSpace(ingesteld))
            return new(ingesteld.Trim());

        var informational = typeof(AppVersie).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return new(string.IsNullOrWhiteSpace(informational) ? Lokaal : informational.Trim());
    }

    public override string ToString() => Tekst;
}
