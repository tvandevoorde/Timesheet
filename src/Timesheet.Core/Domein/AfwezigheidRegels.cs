namespace Timesheet.Core.Domein;

public static class AfwezigheidRegels
{
    /// <summary>Een periode beslaat hoogstens een jaar, zodat een tikfout in het jaartal geen duizenden dagen aanmaakt.</summary>
    public const int MaxPeriodeDagen = 366;

    /// <summary>Hoeveel dagen een afwezigheid telt in het totaal per soort: een hele dag 1, een daghelft 0,5.</summary>
    public static decimal Dagen(AfwezigheidDeel deel) => deel == AfwezigheidDeel.HeleDag ? 1m : 0.5m;
}
