namespace Timesheet.Core.Domein;

public class Registratie
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public DateOnly Datum { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly Stop { get; set; }
    public required string Omschrijving { get; set; }
}
