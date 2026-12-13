using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;

namespace Timesheet.Core.Feestdagen;

/// <summary>
/// Maakt de Belgische feestdagen van een jaar aan de eerste keer dat een gebruiker dat jaar gebruikt (plan.md §6).
/// Elke gebruiker heeft een eigen lijst: alles hier werkt op de feestdagen en jaren van één gebruiker.
/// Diensten lezen feestdagen alleen via <see cref="InPeriodeAsync"/>, dat de generatie garandeert.
/// </summary>
internal static class FeestdagGeneratie
{
    /// <summary>De feestdagen in de periode (niet getrackt), gesorteerd op datum; genereert eerst de jaren die de periode raakt.</summary>
    public static async Task<IReadOnlyList<Feestdag>> InPeriodeAsync(
        IDbContextFactory<TimesheetDbContext> contextFactory, int gebruikerId, DateOnly van, DateOnly tot)
    {
        for (var jaar = van.Year; jaar <= tot.Year; jaar++)
            await ZorgVoorJaarAsync(contextFactory, gebruikerId, jaar);

        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Feestdagen.VanGebruiker(gebruikerId)
            .AsNoTracking()
            .Where(f => f.Datum >= van && f.Datum <= tot)
            .OrderBy(f => f.Datum)
            .ToListAsync();
    }

    /// <summary>
    /// Genereert het jaar als dat nog niet gebeurd is, in een eigen kortlevende context:
    /// de context van de aanroeper blijft onaangeroerd, ook als een gelijktijdige aanroep het jaar al genereerde.
    /// </summary>
    public static async Task ZorgVoorJaarAsync(IDbContextFactory<TimesheetDbContext> contextFactory, int gebruikerId, int jaar)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        if (await db.FeestdagJaren.VanGebruiker(gebruikerId).AnyAsync(j => j.Jaar == jaar))
            return;

        db.FeestdagJaren.Add(new FeestdagJaar { Jaar = jaar, GebruikerId = gebruikerId });
        await OntbrekendeToevoegenAsync(db, gebruikerId, jaar);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Een gelijktijdige aanroep heeft het jaar intussen gegenereerd; die feestdagen gelden.
        }
    }

    /// <summary>Voegt (zonder op te slaan) de wettelijke feestdagen van het jaar toe waarvoor op die datum nog geen feestdag staat.</summary>
    public static async Task<int> OntbrekendeToevoegenAsync(TimesheetDbContext db, int gebruikerId, int jaar)
    {
        var van = Kalenderjaar.EersteDag(jaar);
        var tot = Kalenderjaar.LaatsteDag(jaar);
        var bestaand = (await db.Feestdagen.VanGebruiker(gebruikerId)
                .Where(f => f.Datum >= van && f.Datum <= tot)
                .Select(f => f.Datum)
                .ToListAsync())
            .ToHashSet();

        var ontbrekend = BelgischeFeestdagen.VoorJaar(jaar).Where(f => !bestaand.Contains(f.Datum)).ToList();
        db.Feestdagen.AddRange(ontbrekend.Select(f => new Feestdag { Datum = f.Datum, Naam = f.Naam, GebruikerId = gebruikerId }));
        return ontbrekend.Count;
    }
}
