namespace Timesheet.Core.Domein;

public class Feestdag
{
    public const int MaxNaamLengte = 100;

    public int Id { get; set; }
    public DateOnly Datum { get; set; }
    public required string Naam { get; set; }
}

/// <summary>Onthoudt dat de Belgische feestdagen van een jaar al gegenereerd zijn, zodat verwijderde feestdagen niet terugkomen.</summary>
public class FeestdagJaar
{
    public int Jaar { get; set; }
}
