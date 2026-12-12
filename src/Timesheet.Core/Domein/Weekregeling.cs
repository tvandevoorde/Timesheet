namespace Timesheet.Core.Domein;

public class Weekregeling
{
    public int Id { get; set; }
    public int KlantId { get; set; }
    public Klant Klant { get; set; } = null!;
    public DateOnly GeldigVanaf { get; set; }
    public int WeekMinuten { get; set; }
    public Werkdagen Werkdagen { get; set; } = Werkdagen.MaandagTotVrijdag;
}
