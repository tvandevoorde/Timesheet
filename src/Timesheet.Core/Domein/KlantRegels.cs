using System.Text.RegularExpressions;

namespace Timesheet.Core.Domein;

public static partial class KlantRegels
{
    public const int MaxNaamLengte = 100;
    public const int MaxCodeLengte = 4;

    public static bool IsGeldigeKleur(string kleur) => KleurPatroon().IsMatch(kleur);

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex KleurPatroon();
}
