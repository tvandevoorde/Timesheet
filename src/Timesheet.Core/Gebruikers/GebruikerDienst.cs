using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;

namespace Timesheet.Core.Gebruikers;

public class GebruikerDienst(IDbContextFactory<TimesheetDbContext> contextFactory, TimeProvider klok)
{
    /// <summary>Het id van de gebruiker met dit e-mailadres (genormaliseerd); bestaat die nog niet, dan wordt hij aangemaakt.</summary>
    public async Task<int> OpzoekenOfAanmakenAsync(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Een gebruiker heeft een e-mailadres nodig.", nameof(email));

        await using var db = await contextFactory.CreateDbContextAsync();
        return await OpzoekenOfAanmakenAsync(db, klok, email);
    }

    /// <summary>Zoals <see cref="OpzoekenOfAanmakenAsync(string?)"/>, binnen een bestaande context (en transactie).</summary>
    internal static async Task<int> OpzoekenOfAanmakenAsync(TimesheetDbContext db, TimeProvider klok, string email)
    {
        var genormaliseerd = GebruikerRegels.NormaliseerEmail(email);
        if (await db.Gebruikers.Where(g => g.Email == genormaliseerd).Select(g => (int?)g.Id).SingleOrDefaultAsync() is { } id)
            return id;

        var gebruiker = new Gebruiker { Email = genormaliseerd, AangemaaktOp = klok.GetUtcNow() };
        db.Gebruikers.Add(gebruiker);
        try
        {
            await db.SaveChangesAsync();
            return gebruiker.Id;
        }
        catch (DbUpdateException)
        {
            // Een gelijktijdige aanmelding heeft dezelfde gebruiker intussen aangemaakt.
            db.Entry(gebruiker).State = EntityState.Detached;
            return await db.Gebruikers.Where(g => g.Email == genormaliseerd).Select(g => g.Id).SingleAsync();
        }
    }
}
