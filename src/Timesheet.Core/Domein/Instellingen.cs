namespace Timesheet.Core.Domein;

/// <summary>
/// De algemene instellingen: hoogstens één rij, met <see cref="Id"/> = <see cref="InstellingenRegels.EnigeId"/>.
/// Zonder rij geldt de standaardwaarde; de rij ontstaat bij de eerste aanpassing.
/// </summary>
public class Instellingen
{
    public int Id { get; set; }

    /// <summary>De eigenaar; null alleen voor gegevens uit v1, tot de toewijzing bij de opstart (<see cref="Gebruikers.BestaandeGegevensToewijzing"/>).</summary>
    public int? GebruikerId { get; set; }

    /// <summary>De grens tussen voormiddag en namiddag (plan.md §5.1): een veelvoud van 5 minuten, standaard 12:00.</summary>
    public TimeOnly DaghelftGrens { get; set; }
}
