namespace Timesheet.Core.Domein;

/// <summary>Regels rond een kalenderjaar: welke jaren bruikbaar zijn en waar ze beginnen en eindigen.</summary>
public static class Kalenderjaar
{
    /// <summary>Een jaar waarvan elke dag als <see cref="DateOnly"/> bestaat (1 t.e.m. 9999).</summary>
    public static bool IsGeldig(int jaar) => jaar >= DateOnly.MinValue.Year && jaar <= DateOnly.MaxValue.Year;

    public static DateOnly EersteDag(int jaar) => new(jaar, 1, 1);

    public static DateOnly LaatsteDag(int jaar) => new(jaar, 12, 31);
}
