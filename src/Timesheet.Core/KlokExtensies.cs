namespace Timesheet.Core;

public static class KlokExtensies
{
    /// <summary>De lokale datum van vandaag volgens deze klok.</summary>
    public static DateOnly Vandaag(this TimeProvider klok) => DateOnly.FromDateTime(klok.GetLocalNow().DateTime);
}
