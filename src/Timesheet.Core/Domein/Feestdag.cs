namespace Timesheet.Core.Domein;

public class Feestdag
{
    public int Id { get; set; }
    public DateOnly Datum { get; set; }
    public required string Naam { get; set; }

    /// <summary>De <b>Gebruiker</b> van wie dit is; null alleen voor gegevens uit v1, tot de toewijzing bij de opstart (<see cref="Gebruikers.BestaandeGegevensToewijzing"/>).</summary>
    public int? GebruikerId { get; set; }
}

/// <summary>Onthoudt dat de Belgische feestdagen van een jaar al gegenereerd zijn, zodat verwijderde feestdagen niet terugkomen.</summary>
public class FeestdagJaar
{
    public int Id { get; set; }

    public int Jaar { get; set; }

    /// <summary>De <b>Gebruiker</b> van wie dit is; null alleen voor gegevens uit v1, tot de toewijzing bij de opstart (<see cref="Gebruikers.BestaandeGegevensToewijzing"/>).</summary>
    public int? GebruikerId { get; set; }
}
