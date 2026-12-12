namespace Timesheet.Core.Domein;

/// <summary>Navigeren tussen dagen binnen het bereik van <see cref="DateOnly"/> (01/01/0001 t.e.m. 31/12/9999).</summary>
public static class Kalenderdag
{
    /// <summary>De dag ervoor, of null op de eerste dag die bestaat.</summary>
    public static DateOnly? Vorige(DateOnly datum) => datum == DateOnly.MinValue ? null : datum.AddDays(-1);

    /// <summary>De dag erna, of null op de laatste dag die bestaat.</summary>
    public static DateOnly? Volgende(DateOnly datum) => datum == DateOnly.MaxValue ? null : datum.AddDays(1);

    /// <summary>Alle dagen van <paramref name="van"/> t.e.m. <paramref name="tot"/>, ook als <paramref name="tot"/> de laatste dag is die bestaat.</summary>
    public static IEnumerable<DateOnly> Reeks(DateOnly van, DateOnly tot)
    {
        for (var dagnummer = van.DayNumber; dagnummer <= tot.DayNumber; dagnummer++)
            yield return DateOnly.FromDayNumber(dagnummer);
    }
}
