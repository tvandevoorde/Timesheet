using System.Text.RegularExpressions;

namespace Timesheet.Core.Domein;

public static partial class KlantRegels
{
    public const int MaxNaamLengte = 100;
    public const int MaxCodeLengte = 4;
    public const int MaxProjectNaamLengte = 100;

    /// <summary>Meer uren dan er in een week zitten kan geen weekregeling zijn.</summary>
    public const decimal MaxWeekuren = 168m;

    /// <summary>Melding als de ingevoerde weekuren geen getal zijn.</summary>
    public const string WeekurenGeenGetal = "Vul de weekuren in als getal, bv. 37,5.";

    /// <summary>Lengte van een hexadecimale kleur in de vorm #rrggbb.</summary>
    public const int KleurLengte = 7;

    public const string StandaardKleur = "#1f77b4";

    public static bool IsGeldigeKleur(string kleur) => KleurPatroon().IsMatch(kleur);

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex KleurPatroon();
}
