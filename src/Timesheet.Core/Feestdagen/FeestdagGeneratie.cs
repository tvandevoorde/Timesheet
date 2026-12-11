using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;

namespace Timesheet.Core.Feestdagen;

/// <summary>
/// Maakt de Belgische feestdagen van een jaar aan de eerste keer dat dat jaar gebruikt wordt (plan.md §6).
/// Elke dienst die een jaar gebruikt roept dit op vóór hij feestdagen leest.
/// </summary>
internal static class FeestdagGeneratie
{
    public static async Task ZorgVoorJarenAsync(TimesheetDbContext db, DateOnly van, DateOnly tot)
    {
        for (var jaar = van.Year; jaar <= tot.Year; jaar++)
            await ZorgVoorJaarAsync(db, jaar);
    }

    public static bool IsGeldigJaar(int jaar) => jaar >= DateOnly.MinValue.Year && jaar <= DateOnly.MaxValue.Year;

    public static async Task ZorgVoorJaarAsync(TimesheetDbContext db, int jaar)
    {
        if (!IsGeldigJaar(jaar))
            return;
        if (await db.FeestdagJaren.AnyAsync(j => j.Jaar == jaar))
            return;

        db.FeestdagJaren.Add(new FeestdagJaar { Jaar = jaar });
        await OntbrekendeToevoegenAsync(db, jaar);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Een gelijktijdige aanroep heeft het jaar intussen gegenereerd; die feestdagen gelden.
            db.ChangeTracker.Clear();
        }
    }

    /// <summary>Voegt (zonder op te slaan) de wettelijke feestdagen van het jaar toe waarvoor op die datum nog geen feestdag staat.</summary>
    public static async Task<int> OntbrekendeToevoegenAsync(TimesheetDbContext db, int jaar)
    {
        var wettelijk = BelgischeFeestdagen.VoorJaar(jaar);
        var van = new DateOnly(jaar, 1, 1);
        var tot = new DateOnly(jaar, 12, 31);
        var bestaand = (await db.Feestdagen
                .Where(f => f.Datum >= van && f.Datum <= tot)
                .Select(f => f.Datum)
                .ToListAsync())
            .ToHashSet();

        var ontbrekend = wettelijk.Where(f => !bestaand.Contains(f.Datum)).ToList();
        db.Feestdagen.AddRange(ontbrekend.Select(f => new Feestdag { Datum = f.Datum, Naam = f.Naam }));
        return ontbrekend.Count;
    }
}
