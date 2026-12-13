namespace Timesheet.Core.Gebruikers;

/// <summary>De <b>Gebruiker</b> in wiens timesheet de diensten werken. Die gebruiker bestaat altijd al in de databank.</summary>
public interface IHuidigeGebruiker
{
    ValueTask<int> IdAsync();
}
