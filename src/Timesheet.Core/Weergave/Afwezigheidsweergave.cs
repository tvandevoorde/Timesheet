using Timesheet.Core.Domein;

namespace Timesheet.Core.Weergave;

public static class Afwezigheidsweergave
{
    /// <summary>De volledige naam van het soort (bv. "Verlof").</summary>
    public static string Naam(AfwezigheidSoort soort) => soort switch
    {
        AfwezigheidSoort.Ziekte => "Ziekte",
        AfwezigheidSoort.Verlof => "Verlof",
        AfwezigheidSoort.Opleiding => "Opleiding",
        _ => throw new ArgumentOutOfRangeException(nameof(soort)),
    };

    /// <summary>Het korte label in het jaaroverzicht (plan.md §7.1): "Ziek", "Verlof", "Opl.".</summary>
    public static string Label(AfwezigheidSoort soort) => soort switch
    {
        AfwezigheidSoort.Ziekte => "Ziek",
        AfwezigheidSoort.Verlof => "Verlof",
        AfwezigheidSoort.Opleiding => "Opl.",
        _ => throw new ArgumentOutOfRangeException(nameof(soort)),
    };

    /// <summary>Aantal dagen met eenheid (bv. "1 dag", "3 dagen", "2,5 dagen").</summary>
    public static string Dagen(decimal dagen) =>
        dagen.ToString("0.#", Tijdsweergave.Cultuur) + (dagen == 1 ? " dag" : " dagen");
}
