using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;

namespace Timesheet.Core.Gebruikers;

/// <summary>
/// Geeft bij de opstart, na de migratie, alle rijen zonder eigenaar (de gegevens van v1) aan één ingestelde gebruiker.
/// Daarna zijn er geen rijen zonder eigenaar meer en doet de stap niets.
/// </summary>
public class BestaandeGegevensToewijzing(IDbContextFactory<TimesheetDbContext> contextFactory, TimeProvider klok)
{
    public const string Instelling = "Timesheet:EigenaarBestaandeGegevens";

    /// <summary>Wijst de rijen zonder eigenaar toe en geeft hun aantal terug (0 als er geen waren).</summary>
    /// <param name="eigenaarEmail">Het adres uit <see cref="Instelling"/>; alleen nodig als er rijen zonder eigenaar zijn.</param>
    /// <exception cref="InvalidOperationException">Er zijn rijen zonder eigenaar en er is geen adres ingesteld.</exception>
    public async Task<int> ToewijzenAsync(string? eigenaarEmail)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        await using var transactie = await db.Database.BeginTransactionAsync();

        if (!await HeeftRijenZonderEigenaarAsync(db))
            return 0;
        if (string.IsNullOrWhiteSpace(eigenaarEmail))
            throw new InvalidOperationException(
                $"De databank bevat gegevens zonder eigenaar. Stel {Instelling} in op het e-mailadres van de gebruiker die ze krijgt " +
                $"(als omgevingsvariabele: {Instelling.Replace(":", "__")}).");

        var id = await GebruikerDienst.OpzoekenOfAanmakenAsync(db, klok, eigenaarEmail);
        var aantal =
            await db.Klanten.Where(k => k.GebruikerId == null).ExecuteUpdateAsync(s => s.SetProperty(k => k.GebruikerId, id)) +
            await db.Afwezigheden.Where(a => a.GebruikerId == null).ExecuteUpdateAsync(s => s.SetProperty(a => a.GebruikerId, id)) +
            await db.Feestdagen.Where(f => f.GebruikerId == null).ExecuteUpdateAsync(s => s.SetProperty(f => f.GebruikerId, id)) +
            await db.FeestdagJaren.Where(j => j.GebruikerId == null).ExecuteUpdateAsync(s => s.SetProperty(j => j.GebruikerId, id)) +
            await db.Instellingen.Where(i => i.GebruikerId == null).ExecuteUpdateAsync(s => s.SetProperty(i => i.GebruikerId, id));
        await transactie.CommitAsync();
        return aantal;
    }

    private static async Task<bool> HeeftRijenZonderEigenaarAsync(TimesheetDbContext db) =>
        await db.Klanten.AnyAsync(k => k.GebruikerId == null)
        || await db.Afwezigheden.AnyAsync(a => a.GebruikerId == null)
        || await db.Feestdagen.AnyAsync(f => f.GebruikerId == null)
        || await db.FeestdagJaren.AnyAsync(j => j.GebruikerId == null)
        || await db.Instellingen.AnyAsync(i => i.GebruikerId == null);
}
