namespace Timesheet.Core.Domein;

public class Klant
{
    public int Id { get; set; }
    public required string Naam { get; set; }
    public required string Code { get; set; }
    public required string Kleur { get; set; }
    public bool Gearchiveerd { get; set; }
    public List<Project> Projecten { get; set; } = [];
    public List<Weekregeling> Weekregelingen { get; set; } = [];
}
