namespace Timesheet.Tests;

/// <summary>Klok die altijd hetzelfde tijdstip teruggeeft, voor tests die van "vandaag" afhangen.</summary>
public sealed class VasteKlok(DateTimeOffset nu) : TimeProvider
{
    public static VasteKlok Op(int jaar, int maand, int dag) => new(new DateTimeOffset(jaar, maand, dag, 10, 0, 0, TimeSpan.Zero));

    public override DateTimeOffset GetUtcNow() => nu;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
