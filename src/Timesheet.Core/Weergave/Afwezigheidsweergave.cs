using Timesheet.Core.Berekening;
using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Core.Weergave;

public static class Afwezigheidsweergave
{
    /// <summary>De volledige naam van het soort (bv. "Verlof").</summary>
    public static string Naam(AfwezigheidSoort soort) => soort switch
    {
        AfwezigheidSoort.Ziekte => "Ziekte",
        AfwezigheidSoort.Verlof => "Verlof",
        AfwezigheidSoort.Opleiding => "Opleiding",
        _ => throw new ArgumentOutOfRangeException(nameof(soort)),
    };

    /// <summary>Het deel van de dag in woorden: "hele dag", "voormiddag", "namiddag".</summary>
    public static string Deel(AfwezigheidDeel deel) => deel switch
    {
        AfwezigheidDeel.HeleDag => "hele dag",
        AfwezigheidDeel.Voormiddag => "voormiddag",
        AfwezigheidDeel.Namiddag => "namiddag",
        _ => throw new ArgumentOutOfRangeException(nameof(deel)),
    };

    /// <summary>Soort met eventueel de daghelft, voor meldingen: "Verlof" bij een hele dag, anders bv. "Verlof, voormiddag".</summary>
    public static string Naam(DagAfwezigheid afwezigheid) =>
        afwezigheid.Deel == AfwezigheidDeel.HeleDag ? Naam(afwezigheid.Soort) : $"{Naam(afwezigheid.Soort)}, {Deel(afwezigheid.Deel)}";

    /// <summary>De markering van een daghelft in het jaaroverzicht (plan.md §7.1): "½V", "½N", of leeg bij een hele dag.</summary>
    public static string Markering(AfwezigheidDeel deel) => deel switch
    {
        AfwezigheidDeel.Voormiddag => "½V",
        AfwezigheidDeel.Namiddag => "½N",
        _ => "",
    };

    /// <summary>Label met markering, bv. "Verlof", "Verlof ½V", "Ziek ½N".</summary>
    public static string Label(DagAfwezigheid afwezigheid) =>
        afwezigheid.Deel == AfwezigheidDeel.HeleDag ? Label(afwezigheid.Soort) : $"{Label(afwezigheid.Soort)} {Markering(afwezigheid.Deel)}";

    /// <summary>Het korte label in het jaaroverzicht (plan.md §7.1): "Ziek", "Verlof", "Opl.".</summary>
    public static string Label(AfwezigheidSoort soort) => soort switch
    {
        AfwezigheidSoort.Ziekte => "Ziek",
        AfwezigheidSoort.Verlof => "Verlof",
        AfwezigheidSoort.Opleiding => "Opl.",
        _ => throw new ArgumentOutOfRangeException(nameof(soort)),
    };

    /// <summary>Aantal dagen met eenheid (bv. "1 dag", "3 dagen", "2,5 dagen").</summary>
    public static string Dagen(decimal dagen) =>
        dagen.ToString("0.#", Tijdsweergave.Cultuur) + (dagen == 1 ? " dag" : " dagen");

    /// <summary>De CSS-klasse voor de kleur van het soort (bv. "verlof").</summary>
    public static string CssKlasse(AfwezigheidSoort soort) => soort.ToString().ToLowerInvariant();

    /// <summary>De melding na het toevoegen, bv. "5 dagen toegevoegd. Overgeslagen: zaterdag 07/02/2026 (weekend), …".</summary>
    public static string Toevoeging(AfwezigheidToevoeging toevoeging)
    {
        var melding = $"{Dagen(toevoeging.Aangemaakt.Count)} toegevoegd.";
        if (toevoeging.Overgeslagen.Count > 0)
            melding += " Overgeslagen: " + string.Join(", ", toevoeging.Overgeslagen.Select(o =>
                $"{Tijdsweergave.DagEnDatum(o.Datum)} ({(o.IsWeekend ? "weekend" : o.FeestdagNaam)})")) + ".";
        return melding;
    }
}