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

    /// <summary>Het deel van de dag als keuze of kolomwaarde: "Hele dag", "Voormiddag", "Namiddag".</summary>
    public static string DeelNaam(AfwezigheidDeel deel)
    {
        var naam = Deel(deel);
        return char.ToUpper(naam[0], Tijdsweergave.Cultuur) + naam[1..];
    }

    /// <summary>Soort met eventueel de daghelft, voor meldingen: "Verlof" bij een hele dag, anders bv. "Verlof, voormiddag".</summary>
    public static string Naam(DagAfwezigheid afwezigheid) =>
        afwezigheid.Deel == AfwezigheidDeel.HeleDag ? Naam(afwezigheid.Soort) : $"{Naam(afwezigheid.Soort)}, {Deel(afwezigheid.Deel)}";

    /// <summary>
    /// De tooltip in het jaaroverzicht: <see cref="Naam(DagAfwezigheid)"/>, bij een opleiding met klant aangevuld met de klantcode
    /// (bv. "Opleiding, voormiddag, voor A").
    /// </summary>
    public static string Titel(DagAfwezigheid afwezigheid, IReadOnlyDictionary<int, OverzichtKlant> klanten) =>
        afwezigheid.KlantId is { } klantId && klanten.TryGetValue(klantId, out var klant)
            ? $"{Naam(afwezigheid)}, voor {klant.Code}"
            : Naam(afwezigheid);

    /// <summary>
    /// Wat de afwezigheden van een dag betekenen voor registraties (plan.md §5.1), als zin; null als er geen afwezigheden zijn.
    /// Eén tekst voor de melding op het registratiescherm en de foutmelding bij het opslaan.
    /// </summary>
    /// <param name="dag">Hoe de dag in de zin heet, bv. "deze dag" of "03/02/2026".</param>
    public static string? Registratiebeperking(string dag, IReadOnlyList<DagAfwezigheid> afwezigheden, TimeOnly grens) =>
        AfwezigheidRegels.AfwezigDeel(afwezigheden.Select(a => a.Deel)) switch
        {
            null => null,
            AfwezigheidDeel.HeleDag =>
                $"Op {dag} ben je de hele dag afwezig ({string.Join("; ", afwezigheden.Select(Naam))}); daarop kunnen geen registraties ingevoerd worden.",
            AfwezigheidDeel.Voormiddag =>
                $"Op {dag} ben je in de voormiddag afwezig ({Naam(afwezigheden[0].Soort)}); een registratie moet om of na {Tijdsweergave.Tijd(grens)} starten.",
            AfwezigheidDeel.Namiddag =>
                $"Op {dag} ben je in de namiddag afwezig ({Naam(afwezigheden[0].Soort)}); een registratie moet om of vóór {Tijdsweergave.Tijd(grens)} eindigen.",
            var deel => throw new ArgumentOutOfRangeException(nameof(afwezigheden), deel, "Onbekend deel van de dag."),
        };

    /// <summary>De melding over de afwezigheden bovenaan het registratiescherm, of null als er geen zijn.</summary>
    public static string? Melding(DagTotaal dag) => Registratiebeperking("deze dag", dag.Dag.Afwezigheden, dag.DaghelftGrens);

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