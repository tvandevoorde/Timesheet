using System.Globalization;
using Timesheet.Core.Berekening;
using Timesheet.Core.Domein;

namespace Timesheet.Core.Weergave;

public static class Tijdsweergave
{
    public static readonly CultureInfo Cultuur = CultureInfo.GetCultureInfo("nl-BE");

    /// <summary>Minuten als uu:mm; uren mogen boven 24 gaan (bv. 9120 → "152:00").</summary>
    public static string UurMinuten(int minuten)
    {
        var teken = minuten < 0 ? "-" : "";
        var absoluut = Math.Abs(minuten);
        return $"{teken}{absoluut / 60}:{absoluut % 60:00}";
    }

    /// <summary>Weekminuten als uren met hoogstens twee decimalen (bv. 2250 → "37,5 u").</summary>
    public static string Weekuren(int weekMinuten) =>
        WeekurenVoorInvoer(weekMinuten) + " u";

    /// <summary>Weekminuten als getal voor het invoerveld, met een decimale komma (bv. 2250 → "37,5").</summary>
    public static string WeekurenVoorInvoer(int weekMinuten) =>
        Berekening.Weekuren.UitMinuten(weekMinuten).ToString("0.##", Cultuur);

    /// <summary>
    /// Leest ingevoerde weekuren. Komma en punt gelden allebei als decimaalteken, zodat "37.5" nooit
    /// als 375 gelezen wordt (in nl-BE is de punt een duizendtalscheiding). Duizendtallen en exponenten
    /// worden niet aanvaard. Een minteken wel, zodat de klantdienst het bereik kan melden.
    /// </summary>
    public static bool LeesWeekuren(string? tekst, out decimal weekuren)
    {
        weekuren = 0;
        if (string.IsNullOrWhiteSpace(tekst))
            return false;
        var genormaliseerd = tekst.Trim().Replace(',', '.');
        return decimal.TryParse(genormaliseerd, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out weekuren);
    }

    /// <summary>Tijdstip als HH:mm (bv. "09:00").</summary>
    public static string Tijd(TimeOnly tijd) => tijd.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Datum als dd/MM/yyyy, ongeacht de cultuur van de thread.</summary>
    public static string Datum(DateOnly datum) => datum.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>De volledige naam van de weekdag (bv. "dinsdag").</summary>
    public static string Weekdag(DateOnly datum) => datum.ToString("dddd", Cultuur);

    /// <summary>De verkorte naam van de weekdag, voor het jaaroverzicht (bv. "di").</summary>
    public static string KorteWeekdag(DateOnly datum) => Cultuur.DateTimeFormat.GetAbbreviatedDayName(datum.DayOfWeek);

    /// <summary>De verkorte naam van één werkdag (bv. Zaterdag → "za").</summary>
    public static string KorteWerkdag(Werkdagen dag) => Cultuur.DateTimeFormat.GetAbbreviatedDayName(WerkdagenRegels.Weekdag(dag));

    /// <summary>De volledige naam van één werkdag (bv. Zaterdag → "zaterdag").</summary>
    public static string Werkdag(Werkdagen dag) => Cultuur.DateTimeFormat.GetDayName(WerkdagenRegels.Weekdag(dag));

    /// <summary>De gekozen werkdagen, maandag eerst (bv. "ma di do").</summary>
    public static string GekozenWerkdagen(Werkdagen werkdagen) =>
        string.Join(' ', WerkdagenRegels.Week.Where(d => werkdagen.HasFlag(d)).Select(KorteWerkdag));

    /// <summary>De naam van een maand (1–12), bv. "februari".</summary>
    public static string Maand(int maand) => Cultuur.DateTimeFormat.GetMonthName(maand);

    /// <summary>Datum voluit met weekdag (bv. "dinsdag 21 juli 2026").</summary>
    public static string LangeDatum(DateOnly datum) => datum.ToString("dddd d MMMM yyyy", Cultuur);

    /// <summary>Weekdag en datum (bv. "dinsdag 03/02/2026").</summary>
    public static string DagEnDatum(DateOnly datum) => $"{Weekdag(datum)} {Datum(datum)}";

    private const string IsoFormaat = "yyyy-MM-dd";

    /// <summary>Datum als yyyy-MM-dd, voor routes en datumvelden.</summary>
    public static string IsoDatum(DateOnly datum) => datum.ToString(IsoFormaat, CultureInfo.InvariantCulture);

    public static bool LeesIsoDatum(string? tekst, out DateOnly datum) =>
        DateOnly.TryParseExact(tekst, IsoFormaat, CultureInfo.InvariantCulture, DateTimeStyles.None, out datum);
}
