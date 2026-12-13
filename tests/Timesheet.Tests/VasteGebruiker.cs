using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;

namespace Timesheet.Tests;

/// <summary>Huidige gebruiker die altijd dezelfde <b>Gebruiker</b> is, naar het voorbeeld van <see cref="VasteKlok"/>.</summary>
public sealed class VasteGebruiker(int id) : IHuidigeGebruiker
{
    /// <summary>Het adres van de standaardgebruiker waarmee de dienst-tests werken.</summary>
    public const string StandaardEmail = "standaard@voorbeeld.be";

    public int Id => id;

    public ValueTask<int> IdAsync() => ValueTask.FromResult(id);

    /// <summary>Maakt de gebruiker aan in de databank en geeft hem terug als huidige gebruiker.</summary>
    public static VasteGebruiker In(TestDatabank databank, string email = StandaardEmail)
    {
        using var context = databank.CreateDbContext();
        var gebruiker = new Gebruiker { Email = email, AangemaaktOp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) };
        context.Gebruikers.Add(gebruiker);
        context.SaveChanges();
        return new VasteGebruiker(gebruiker.Id);
    }

    /// <summary>De gebruiker met dit (genormaliseerde) adres, die al in de databank staat.</summary>
    public static VasteGebruiker Bestaand(TestDatabank databank, string email)
    {
        using var context = databank.CreateDbContext();
        return new VasteGebruiker(context.Gebruikers.Single(g => g.Email == email).Id);
    }
}
