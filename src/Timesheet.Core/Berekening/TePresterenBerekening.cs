namespace Timesheet.Core.Berekening;

/// <summary>Een weekregeling zoals de rekenregels ze nodig hebben: vanaf welke dag hoeveel minuten per week.</summary>
public readonly record struct RegelingPeriode(DateOnly GeldigVanaf, int WeekMinuten);

/// <summary>
/// Pure rekenregels voor de te presteren uren (plan.md §4). Geen databanktoegang; alles in hele minuten.
/// </summary>
public static class TePresterenBerekening
{
    public const int Werkdagen = 5;

    /// <summary>De weekregeling met de grootste geldig-vanaf ≤ dag, of null als er geen geldt.</summary>
    public static int? GeldendeWeekMinuten(IEnumerable<RegelingPeriode> regelingen, DateOnly dag)
    {
        RegelingPeriode? geldend = null;
        foreach (var regeling in regelingen)
        {
            if (regeling.GeldigVanaf <= dag && (geldend is null || regeling.GeldigVanaf > geldend.Value.GeldigVanaf))
                geldend = regeling;
        }
        return geldend?.WeekMinuten;
    }

    /// <summary>De dagwaarde van een weekregeling: weekminuten / 5, afgerond op de minuut (weg van nul).</summary>
    public static int DagMinuten(int weekMinuten) =>
        (int)Math.Round(weekMinuten / (decimal)Werkdagen, MidpointRounding.AwayFromZero);

    public static bool IsWeekend(DateOnly dag) => dag.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>Basis te presteren minuten voor een klant op een dag (plan.md §4.1).</summary>
    public static int Basis(IEnumerable<RegelingPeriode> regelingen, DateOnly dag)
    {
        if (IsWeekend(dag))
            return 0;
        return GeldendeWeekMinuten(regelingen, dag) is { } weekMinuten ? DagMinuten(weekMinuten) : 0;
    }
}
