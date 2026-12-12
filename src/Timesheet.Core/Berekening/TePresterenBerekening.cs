using Timesheet.Core.Domein;

namespace Timesheet.Core.Berekening;

/// <summary>Een weekregeling zoals de rekenregels ze nodig hebben: vanaf welke dag hoeveel minuten per week, op welke werkdagen.</summary>
public readonly record struct WeekregelingPeriode(DateOnly GeldigVanaf, int WeekMinuten, Werkdagen Werkdagen);

/// <summary>Gepresteerde en te presteren minuten van één klant op één dag.</summary>
public record KlantDag(int KlantId, int GepresteerdeMinuten, int TePresterenMinuten);

/// <summary>Een afwezigheid zoals ze op een dag staat: welk soort, voor de hele dag of één daghelft.</summary>
/// <param name="KlantId">Alleen bij een opleiding met klant: de klant voor wie ze als gepresteerd telt.</param>
public record DagAfwezigheid(AfwezigheidSoort Soort, AfwezigheidDeel Deel, int? KlantId = null);

/// <summary>Eén dag in het jaaroverzicht, met alleen de klanten die die dag iets te presteren of gepresteerd hebben.</summary>
/// <param name="FeestdagNaam">De naam van de feestdag op die dag, of null als het geen feestdag is.</param>
/// <param name="Afwezigheden">De afwezigheden op die dag (hele dag, of voormiddag vóór namiddag); leeg als er geen zijn.</param>
public record DagOverzicht(
    DateOnly Datum, bool IsWeekend, bool IsVandaag, string? FeestdagNaam, IReadOnlyList<DagAfwezigheid> Afwezigheden, IReadOnlyList<KlantDag> Klanten)
{
    public bool IsFeestdag => FeestdagNaam is not null;

    /// <summary>
    /// De klanten waarvoor die dag iets geboekt is (registraties of een opleiding met die klant), voor de dagcel van het
    /// jaaroverzicht. De te presteren uren van de andere klanten tellen wel mee in het maandtotaal.
    /// </summary>
    public IEnumerable<KlantDag> GeboekteKlanten => Klanten.Where(k => k.GepresteerdeMinuten > 0);

    /// <summary>Het soort afwezigheid voor de hele dag, of null als er geen is (een halve dag telt hier niet).</summary>
    public AfwezigheidSoort? HeleDagAfwezigheid =>
        Afwezigheden.FirstOrDefault(a => a.Deel == AfwezigheidDeel.HeleDag)?.Soort;
}

/// <summary>Maandtotaal van één klant.</summary>
public record KlantTotaal(int KlantId, int GepresteerdeMinuten, int TePresterenMinuten);

/// <summary>
/// Pure rekenregels voor de te presteren uren (plan.md §4). Geen databanktoegang; alles in hele minuten.
/// </summary>
public static class TePresterenBerekening
{
    /// <summary>De weekminuten van de regeling die op een dag geldt, of null als er geen geldt.</summary>
    public static int? GeldendeWeekMinuten(IEnumerable<WeekregelingPeriode> regelingen, DateOnly dag) =>
        GeldendeRegeling(regelingen, dag)?.WeekMinuten;

    /// <summary>De weekregeling met de grootste geldig-vanaf ≤ dag, of null als er geen geldt (§4.1 stap 1).</summary>
    public static WeekregelingPeriode? GeldendeRegeling(IEnumerable<WeekregelingPeriode> regelingen, DateOnly dag)
    {
        WeekregelingPeriode? geldend = null;
        foreach (var regeling in regelingen)
        {
            if (regeling.GeldigVanaf <= dag && (geldend is null || regeling.GeldigVanaf > geldend.Value.GeldigVanaf))
                geldend = regeling;
        }
        return geldend;
    }

    /// <summary>
    /// De dagwaarde van een weekregeling: weekminuten / aantal gekozen werkdagen, afgerond op de minuut (weg van nul).
    /// Zonder werkdagen is er niets te presteren.
    /// </summary>
    public static int DagMinuten(int weekMinuten, Werkdagen werkdagen) =>
        WerkdagenRegels.Aantal(werkdagen) is var aantal and > 0
            ? (int)Math.Round(weekMinuten / (decimal)aantal, MidpointRounding.AwayFromZero)
            : 0;

    public static bool IsWeekend(DateOnly dag) => dag.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>
    /// Basis te presteren minuten voor een klant op een dag (§4.1): de dagwaarde op de werkdagen van de geldende regeling,
    /// 0 op de andere dagen en op feestdagen.
    /// </summary>
    public static int Basis(IEnumerable<WeekregelingPeriode> regelingen, DateOnly dag, bool isFeestdag)
    {
        if (isFeestdag || GeldendeRegeling(regelingen, dag) is not { } regeling || !WerkdagenRegels.Bevat(regeling.Werkdagen, dag))
            return 0;
        return DagMinuten(regeling.WeekMinuten, regeling.Werkdagen);
    }

    /// <summary>
    /// De minuten van de basis die een deel van de dag beslaat (§4.2): voormiddag = round(basis / 2),
    /// namiddag = basis − voormiddag, zodat VM + NM altijd exact de basis is; hele dag = basis.
    /// </summary>
    public static int DeelMinuten(int basis, AfwezigheidDeel deel)
    {
        var voormiddag = (int)Math.Round(basis / 2m, MidpointRounding.AwayFromZero);
        return deel switch
        {
            AfwezigheidDeel.HeleDag => basis,
            AfwezigheidDeel.Voormiddag => voormiddag,
            AfwezigheidDeel.Namiddag => basis - voormiddag,
            _ => throw new ArgumentOutOfRangeException(nameof(deel)),
        };
    }

    /// <summary>
    /// Te presteren minuten na afwezigheden (§4.3): elke afwezigheid trekt de minuten van haar deel af, voor alle klanten.
    /// Een hele dag of VM + NM laat dus niets over.
    /// </summary>
    public static int TePresteren(int basis, IEnumerable<AfwezigheidDeel> afwezigeDelen) =>
        Math.Max(0, basis - afwezigeDelen.Sum(deel => DeelMinuten(basis, deel)));

    /// <summary>
    /// Gepresteerde en te presteren minuten van klant <paramref name="klantId"/> op een dag (§4.3, §4.4).
    /// Een opleiding met deze klant laat de te presteren minuten ongewijzigd en telt haar minuten als gepresteerd;
    /// elke andere afwezigheid (ook een opleiding met een andere klant) trekt haar minuten af van de te presteren minuten.
    /// </summary>
    public static KlantDag KlantDag(int klantId, int basis, int registratieMinuten, IEnumerable<DagAfwezigheid> afwezigheden)
    {
        var lijst = afwezigheden.ToList();
        var opleidingMinuten = lijst.Where(a => VoorKlant(a, klantId)).Sum(a => DeelMinuten(basis, a.Deel));
        var tePresteren = TePresteren(basis, lijst.Where(a => !VoorKlant(a, klantId)).Select(a => a.Deel));
        return new KlantDag(klantId, registratieMinuten + opleidingMinuten, tePresteren);
    }

    private static bool VoorKlant(DagAfwezigheid afwezigheid, int klantId) =>
        afwezigheid.Soort == AfwezigheidSoort.Opleiding && afwezigheid.KlantId == klantId;

    /// <summary>Gepresteerde minuten: de som van (stop − start) over de registraties (§4.4).</summary>
    public static int GepresteerdeMinuten(IEnumerable<(TimeOnly Start, TimeOnly Stop)> registraties) =>
        registraties.Sum(r => RegistratieRegels.DuurMinuten(r.Start, r.Stop));

    /// <summary>Een klant verschijnt in een dagcel of maandtotaal als er iets te presteren of gepresteerd is.</summary>
    public static bool IsZichtbaar(int gepresteerdeMinuten, int tePresterenMinuten) =>
        gepresteerdeMinuten > 0 || tePresterenMinuten > 0;

    /// <summary>Maandtotaal per klant: de som van de dagen (§4.5), alleen voor zichtbare klanten.</summary>
    public static IReadOnlyList<KlantTotaal> MaandTotalen(IEnumerable<DagOverzicht> dagen) =>
        dagen
            .SelectMany(d => d.Klanten)
            .GroupBy(r => r.KlantId)
            .Select(g => new KlantTotaal(g.Key, g.Sum(r => r.GepresteerdeMinuten), g.Sum(r => r.TePresterenMinuten)))
            .Where(t => IsZichtbaar(t.GepresteerdeMinuten, t.TePresterenMinuten))
            .ToList();
}
