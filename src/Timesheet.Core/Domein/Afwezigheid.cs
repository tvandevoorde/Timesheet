namespace Timesheet.Core.Domein;

public enum AfwezigheidSoort
{
    Ziekte,
    Verlof,
    Opleiding,
}

/// <summary>Welk deel van de dag een afwezigheid beslaat: de hele dag of één <b>Daghelft</b>.</summary>
public enum AfwezigheidDeel
{
    HeleDag,
    Voormiddag,
    Namiddag,
}

/// <summary>Een afwezigheid op één dag; een periode wordt als één afwezigheid per werkdag opgeslagen (plan.md §3).</summary>
public class Afwezigheid
{
    public int Id { get; set; }
    public DateOnly Datum { get; set; }
    public AfwezigheidSoort Soort { get; set; }
    public AfwezigheidDeel Deel { get; set; }

    /// <summary>De <b>Gebruiker</b> van wie dit is; null alleen voor gegevens uit v1, tot de toewijzing bij de opstart (<see cref="Gebruikers.BestaandeGegevensToewijzing"/>).</summary>
    public int? GebruikerId { get; set; }

    /// <summary>Alleen bij <see cref="AfwezigheidSoort.Opleiding"/>: de klant voor wie de opleiding als gepresteerd telt.</summary>
    public int? KlantId { get; set; }
    public Klant? Klant { get; set; }
}
