using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;

namespace Timesheet.Core.Diensten;

public record KlantInvoer(string Naam, string Code, string Kleur);

public record KlantItem(int Id, string Naam, string Code, string Kleur);

public class KlantDienst(IDbContextFactory<TimesheetDbContext> contextFactory)
{
    private static readonly Expression<Func<Klant, KlantItem>> NaarItem =
        k => new KlantItem(k.Id, k.Naam, k.Code, k.Kleur);

    public async Task<IReadOnlyList<KlantItem>> LijstAsync()
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Klanten.OrderBy(k => k.Naam).Select(NaarItem).ToListAsync();
    }

    public async Task<KlantItem?> OphalenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Klanten.Where(k => k.Id == id).Select(NaarItem).SingleOrDefaultAsync();
    }

    public async Task<Resultaat<int>> AanmakenAsync(KlantInvoer invoer)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var genormaliseerd = Normaliseer(invoer);
        var fouten = await ValideerAsync(db, genormaliseerd, bestaandeId: null);
        if (fouten.Count > 0)
            return Resultaat<int>.Mislukt(fouten);

        var klant = new Klant { Naam = genormaliseerd.Naam, Code = genormaliseerd.Code, Kleur = genormaliseerd.Kleur };
        db.Klanten.Add(klant);
        if (await OpslaanAsync(db) is { } fout)
            return Resultaat<int>.Mislukt([fout]);
        return Resultaat<int>.Ok(klant.Id);
    }

    public async Task<Resultaat> AanpassenAsync(int id, KlantInvoer invoer)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var klant = await db.Klanten.FindAsync(id);
        if (klant is null)
            return Resultaat.Mislukt(["Deze klant bestaat niet (meer)."]);

        var genormaliseerd = Normaliseer(invoer);
        var fouten = await ValideerAsync(db, genormaliseerd, bestaandeId: id);
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        klant.Naam = genormaliseerd.Naam;
        klant.Code = genormaliseerd.Code;
        klant.Kleur = genormaliseerd.Kleur;
        if (await OpslaanAsync(db) is { } fout)
            return Resultaat.Mislukt([fout]);
        return Resultaat.Ok();
    }

    /// <summary>
    /// Slaat op; een botsing op een unieke index (bv. door een gelijktijdige wijziging na de validatie)
    /// wordt een Nederlandstalige foutmelding in plaats van een exception.
    /// </summary>
    private static async Task<string?> OpslaanAsync(TimesheetDbContext db)
    {
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            return "De klant kon niet opgeslagen worden: naam of code is intussen al in gebruik.";
        }
    }

    private static KlantInvoer Normaliseer(KlantInvoer invoer) => new(
        (invoer.Naam ?? "").Trim(),
        (invoer.Code ?? "").Trim().ToUpperInvariant(),
        (invoer.Kleur ?? "").Trim());

    private static async Task<List<string>> ValideerAsync(TimesheetDbContext db, KlantInvoer invoer, int? bestaandeId)
    {
        var fouten = new List<string>();

        if (invoer.Naam.Length == 0)
            fouten.Add("De naam is verplicht.");
        else if (invoer.Naam.Length > KlantRegels.MaxNaamLengte)
            fouten.Add($"De naam mag maximaal {KlantRegels.MaxNaamLengte} tekens lang zijn.");

        if (invoer.Code.Length == 0)
            fouten.Add("De klantcode is verplicht.");
        else if (invoer.Code.Length > KlantRegels.MaxCodeLengte)
            fouten.Add($"De klantcode mag maximaal {KlantRegels.MaxCodeLengte} tekens lang zijn.");

        if (!KlantRegels.IsGeldigeKleur(invoer.Kleur))
            fouten.Add("De kleur moet een hexadecimale kleur zijn, bv. #1f77b4.");

        if (fouten.Count > 0)
            return fouten;

        if (await db.Klanten.AnyAsync(k => k.Naam == invoer.Naam && k.Id != bestaandeId))
            fouten.Add($"Er bestaat al een klant met naam '{invoer.Naam}'.");
        if (await db.Klanten.AnyAsync(k => k.Code == invoer.Code && k.Id != bestaandeId))
            fouten.Add($"Er bestaat al een klant met klantcode '{invoer.Code}'.");

        return fouten;
    }
}
