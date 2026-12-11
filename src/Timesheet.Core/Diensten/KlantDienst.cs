using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;

namespace Timesheet.Core.Diensten;

public record KlantInvoer(string Naam, string Code, string Kleur);

public record KlantItem(int Id, string Naam, string Code, string Kleur, bool Gearchiveerd);

public record ProjectItem(int Id, int KlantId, string Naam, bool Gearchiveerd);

public class KlantDienst(IDbContextFactory<TimesheetDbContext> contextFactory)
{
    private const string KlantBestaatNiet = "Deze klant bestaat niet (meer).";
    private const string ProjectBestaatNiet = "Dit project bestaat niet (meer).";
    private const string KlantNietOpgeslagen = "De klant kon niet opgeslagen worden: naam of code is intussen al in gebruik.";
    private const string ProjectNietOpgeslagen = "Het project kon niet opgeslagen worden: de naam is intussen al in gebruik.";

    private static readonly Expression<Func<Klant, KlantItem>> NaarItem =
        k => new KlantItem(k.Id, k.Naam, k.Code, k.Kleur, k.Gearchiveerd);

    public async Task<IReadOnlyList<KlantItem>> LijstAsync(bool inclusiefGearchiveerd = false)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Klanten
            .Where(k => inclusiefGearchiveerd || !k.Gearchiveerd)
            .OrderBy(k => k.Naam)
            .Select(NaarItem)
            .ToListAsync();
    }

    public async Task<Resultaat> ArchiverenAsync(int id, bool gearchiveerd)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var klant = await db.Klanten.FindAsync(id);
        if (klant is null)
            return Resultaat.Mislukt([KlantBestaatNiet]);

        klant.Gearchiveerd = gearchiveerd;
        await db.SaveChangesAsync();
        return Resultaat.Ok();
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
            return Resultaat.Mislukt([KlantBestaatNiet]);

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

    /// <summary>Verwijdert een klant, alleen zolang er niets naar verwijst (anders: archiveren).</summary>
    public async Task<Resultaat> VerwijderenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var klant = await db.Klanten.FindAsync(id);
        if (klant is null)
            return Resultaat.Mislukt([KlantBestaatNiet]);

        var aantalProjecten = await db.Projecten.CountAsync(p => p.KlantId == id);
        if (aantalProjecten > 0)
            return Resultaat.Mislukt([
                $"Deze klant heeft nog {aantalProjecten} project(en) en kan niet verwijderd worden. Archiveer de klant in de plaats."
            ]);

        db.Klanten.Remove(klant);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>
    /// Verwijdert een project. Er bestaan nog geen verwijzingen naar projecten;
    /// zodra registraties bestaan (ticket 04) wordt verwijderen geweigerd als er registraties op staan.
    /// </summary>
    public async Task<Resultaat> ProjectVerwijderenAsync(int projectId)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var project = await db.Projecten.FindAsync(projectId);
        if (project is null)
            return Resultaat.Mislukt([ProjectBestaatNiet]);

        db.Projecten.Remove(project);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    public async Task<IReadOnlyList<ProjectItem>> ProjectenAsync(int klantId, bool inclusiefGearchiveerd = false)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Projecten
            .Where(p => p.KlantId == klantId && (inclusiefGearchiveerd || !p.Gearchiveerd))
            .OrderBy(p => p.Naam)
            .Select(p => new ProjectItem(p.Id, p.KlantId, p.Naam, p.Gearchiveerd))
            .ToListAsync();
    }

    public async Task<Resultaat<int>> ProjectToevoegenAsync(int klantId, string naam)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        if (!await db.Klanten.AnyAsync(k => k.Id == klantId))
            return Resultaat<int>.Mislukt([KlantBestaatNiet]);

        naam = (naam ?? "").Trim();
        var fouten = await ValideerProjectAsync(db, klantId, naam, bestaandeId: null);
        if (fouten.Count > 0)
            return Resultaat<int>.Mislukt(fouten);

        var project = new Project { KlantId = klantId, Naam = naam };
        db.Projecten.Add(project);
        if (await OpslaanAsync(db, ProjectNietOpgeslagen) is { } fout)
            return Resultaat<int>.Mislukt([fout]);
        return Resultaat<int>.Ok(project.Id);
    }

    public async Task<Resultaat> ProjectHernoemenAsync(int projectId, string naam)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var project = await db.Projecten.FindAsync(projectId);
        if (project is null)
            return Resultaat.Mislukt([ProjectBestaatNiet]);

        naam = (naam ?? "").Trim();
        var fouten = await ValideerProjectAsync(db, project.KlantId, naam, bestaandeId: projectId);
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        project.Naam = naam;
        if (await OpslaanAsync(db, ProjectNietOpgeslagen) is { } fout)
            return Resultaat.Mislukt([fout]);
        return Resultaat.Ok();
    }

    public async Task<Resultaat> ProjectArchiverenAsync(int projectId, bool gearchiveerd)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var project = await db.Projecten.FindAsync(projectId);
        if (project is null)
            return Resultaat.Mislukt([ProjectBestaatNiet]);

        project.Gearchiveerd = gearchiveerd;
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    private static async Task<List<string>> ValideerProjectAsync(TimesheetDbContext db, int klantId, string naam, int? bestaandeId)
    {
        var fouten = new List<string>();
        if (naam.Length == 0)
            fouten.Add("De projectnaam is verplicht.");
        else if (naam.Length > KlantRegels.MaxProjectNaamLengte)
            fouten.Add($"De projectnaam mag maximaal {KlantRegels.MaxProjectNaamLengte} tekens lang zijn.");
        else if (await db.Projecten.AnyAsync(p => p.KlantId == klantId && p.Naam == naam && p.Id != bestaandeId))
            fouten.Add($"Deze klant heeft al een project '{naam}'.");
        return fouten;
    }

    /// <summary>
    /// Slaat op; een botsing op een unieke index (bv. door een gelijktijdige wijziging na de validatie)
    /// wordt een Nederlandstalige foutmelding in plaats van een exception.
    /// </summary>
    private static async Task<string?> OpslaanAsync(TimesheetDbContext db, string foutmelding = KlantNietOpgeslagen)
    {
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            return foutmelding;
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
