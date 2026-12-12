namespace Timesheet.Core.Domein;

/// <summary>De weekdagen waarop bij een klant gewerkt wordt volgens een weekregeling.</summary>
[Flags]
public enum Werkdagen
{
    Geen = 0,
    Maandag = 1,
    Dinsdag = 2,
    Woensdag = 4,
    Donderdag = 8,
    Vrijdag = 16,
    Zaterdag = 32,
    Zondag = 64,
    MaandagTotVrijdag = Maandag | Dinsdag | Woensdag | Donderdag | Vrijdag,
}

public static class WerkdagenRegels
{
    /// <summary>De zeven weekdagen in Belgische volgorde (maandag eerst), voor invoer en weergave.</summary>
    public static readonly IReadOnlyList<Werkdagen> Week =
        [Werkdagen.Maandag, Werkdagen.Dinsdag, Werkdagen.Woensdag, Werkdagen.Donderdag, Werkdagen.Vrijdag, Werkdagen.Zaterdag, Werkdagen.Zondag];

    /// <summary>De werkdag die bij een datum hoort.</summary>
    public static Werkdagen Van(DateOnly dag) => dag.DayOfWeek switch
    {
        DayOfWeek.Monday => Werkdagen.Maandag,
        DayOfWeek.Tuesday => Werkdagen.Dinsdag,
        DayOfWeek.Wednesday => Werkdagen.Woensdag,
        DayOfWeek.Thursday => Werkdagen.Donderdag,
        DayOfWeek.Friday => Werkdagen.Vrijdag,
        DayOfWeek.Saturday => Werkdagen.Zaterdag,
        _ => Werkdagen.Zondag,
    };

    /// <summary>De weekdag van één werkdag (bv. Zaterdag → Saturday).</summary>
    public static DayOfWeek Weekdag(Werkdagen dag) => dag switch
    {
        Werkdagen.Maandag => DayOfWeek.Monday,
        Werkdagen.Dinsdag => DayOfWeek.Tuesday,
        Werkdagen.Woensdag => DayOfWeek.Wednesday,
        Werkdagen.Donderdag => DayOfWeek.Thursday,
        Werkdagen.Vrijdag => DayOfWeek.Friday,
        Werkdagen.Zaterdag => DayOfWeek.Saturday,
        Werkdagen.Zondag => DayOfWeek.Sunday,
        _ => throw new ArgumentOutOfRangeException(nameof(dag), dag, "Verwacht precies één werkdag."),
    };

    public static bool Bevat(Werkdagen werkdagen, DateOnly dag) => werkdagen.HasFlag(Van(dag));

    public static int Aantal(Werkdagen werkdagen) => Week.Count(d => werkdagen.HasFlag(d));
}
