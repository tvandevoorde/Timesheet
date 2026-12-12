namespace Timesheet.Core.Domein;

public static class AfwezigheidRegels
{
    /// <summary>Een periode beslaat hoogstens een jaar, zodat een tikfout in het jaartal geen duizenden dagen aanmaakt.</summary>
    public const int MaxPeriodeDagen = 366;

    /// <summary>Alleen een opleiding kan een klant aanduiden (plan.md §5.2).</summary>
    public static bool KlantToegestaan(AfwezigheidSoort soort) => soort == AfwezigheidSoort.Opleiding;

    /// <summary>Hoeveel dagen een afwezigheid telt in het totaal per soort: een hele dag 1, een daghelft 0,5.</summary>
    public static decimal Dagen(AfwezigheidDeel deel) => deel == AfwezigheidDeel.HeleDag ? 1m : 0.5m;

    /// <summary>Twee afwezigheden op dezelfde dag botsen (plan.md §5.2): een hele dag sluit alles uit, en per daghelft hoogstens één.</summary>
    public static bool Botsen(AfwezigheidDeel a, AfwezigheidDeel b) =>
        a == AfwezigheidDeel.HeleDag || b == AfwezigheidDeel.HeleDag || a == b;

    /// <summary>Er blijft niets van de dag over: een hele dag, of voormiddag én namiddag.</summary>
    public static bool HeleDagAfwezig(IEnumerable<AfwezigheidDeel> delen)
    {
        var lijst = delen.ToList();
        return lijst.Contains(AfwezigheidDeel.HeleDag)
               || (lijst.Contains(AfwezigheidDeel.Voormiddag) && lijst.Contains(AfwezigheidDeel.Namiddag));
    }

    /// <summary>
    /// Een registratie mag op een dag met deze afwezige delen (plan.md §5.1): niet bij een hele dag of VM + NM,
    /// bij een voormiddag start ≥ grens, bij een namiddag stop ≤ grens.
    /// </summary>
    public static bool RegistratieToegestaan(IReadOnlyCollection<AfwezigheidDeel> delen, TimeOnly start, TimeOnly stop, TimeOnly grens) =>
        !HeleDagAfwezig(delen)
        && (!delen.Contains(AfwezigheidDeel.Voormiddag) || start >= grens)
        && (!delen.Contains(AfwezigheidDeel.Namiddag) || stop <= grens);
}
