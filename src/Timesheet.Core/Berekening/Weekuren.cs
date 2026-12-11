namespace Timesheet.Core.Berekening;

/// <summary>Omrekening tussen weekuren (zoals de gebruiker ze invoert, bv. 37,5) en de opgeslagen hele minuten.</summary>
public static class Weekuren
{
    public static int NaarMinuten(decimal weekuren) => (int)Math.Round(weekuren * 60, MidpointRounding.AwayFromZero);

    public static decimal UitMinuten(int weekMinuten) => weekMinuten / 60m;
}
