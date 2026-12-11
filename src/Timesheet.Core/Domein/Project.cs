namespace Timesheet.Core.Domein;

public class Project
{
    public int Id { get; set; }
    public int KlantId { get; set; }
    public Klant Klant { get; set; } = null!;
    public required string Naam { get; set; }
    public bool Gearchiveerd { get; set; }
    public List<Registratie> Registraties { get; set; } = [];
}
