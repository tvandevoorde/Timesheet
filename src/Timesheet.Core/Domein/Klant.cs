namespace Timesheet.Core.Domein;

public class Klant
{
    public int Id { get; set; }
    public required string Naam { get; set; }
    public required string Code { get; set; }
    public required string Kleur { get; set; }
    public bool Gearchiveerd { get; set; }

    /// <summary>De <b>Gebruiker</b> van wie dit is; null alleen voor gegevens uit v1, tot de toewijzing bij de opstart (<see cref="Gebruikers.BestaandeGegevensToewijzing"/>).</summary>
    public int? GebruikerId { get; set; }

    public List<Project> Projecten { get; set; } = [];
    public List<Weekregeling> Weekregelingen { get; set; } = [];
}
