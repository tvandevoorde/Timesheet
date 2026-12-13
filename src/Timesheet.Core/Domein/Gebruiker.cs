namespace Timesheet.Core.Domein;

/// <summary>De persoon die aanmeldt en een eigen, afgescheiden timesheet heeft; herkend aan het e-mailadres.</summary>
public class Gebruiker
{
    public int Id { get; set; }

    /// <summary>Genormaliseerd (getrimd, kleine letters, zie <see cref="Gebruikers.GebruikerRegels.NormaliseerEmail"/>) en uniek.</summary>
    public required string Email { get; set; }

    public DateTimeOffset AangemaaktOp { get; set; }
}
