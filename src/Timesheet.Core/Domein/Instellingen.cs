namespace Timesheet.Core.Domein;

/// <summary>De algemene instellingen: altijd precies één rij, met <see cref="Id"/> = <see cref="InstellingenRegels.EnigeId"/>.</summary>
public class Instellingen
{
    public int Id { get; set; }

    /// <summary>De grens tussen voormiddag en namiddag (plan.md §5.1): een veelvoud van 5 minuten, standaard 12:00.</summary>
    public TimeOnly DaghelftGrens { get; set; }
}
