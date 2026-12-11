namespace Timesheet.Core.Domein;

public static class RegistratieRegels
{
    public const int MaxOmschrijvingLengte = 500;

    /// <summary>Start- en stoptijden liggen op een veelvoud van zoveel minuten.</summary>
    public const int TijdStapMinuten = 5;

    /// <summary>Twee tijdsblokken op dezelfde dag overlappen; aansluitende blokken (10:00–12:00 en 12:00–13:00) niet.</summary>
    public static bool Overlappen(TimeOnly startA, TimeOnly stopA, TimeOnly startB, TimeOnly stopB) =>
        startA < stopB && startB < stopA;

    public static int DuurMinuten(TimeOnly start, TimeOnly stop) => (int)(stop - start).TotalMinutes;

    public static bool OpTijdStap(TimeOnly tijd) =>
        tijd.Second == 0 && tijd.Millisecond == 0 && tijd.Minute % TijdStapMinuten == 0;
}
