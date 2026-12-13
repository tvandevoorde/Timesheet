namespace Timesheet.Core.Domein;

/// <summary>
/// De algemene instellingen van een <b>Gebruiker</b>: hoogstens één rij per gebruiker,
/// aangemaakt met de standaardwaarden bij het eerste gebruik.
/// </summary>
public class Instellingen
{
    public int Id { get; set; }

    /// <summary>De <b>Gebruiker</b> van wie dit is; null alleen voor gegevens uit v1, tot de toewijzing bij de opstart (<see cref="Gebruikers.BestaandeGegevensToewijzing"/>).</summary>
    public int? GebruikerId { get; set; }

    /// <summary>De grens tussen voormiddag en namiddag (plan.md §5.1): een veelvoud van 5 minuten, standaard 12:00.</summary>
    public TimeOnly DaghelftGrens { get; set; }
}
