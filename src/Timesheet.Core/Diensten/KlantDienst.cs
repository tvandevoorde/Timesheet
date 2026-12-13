using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

public record KlantInvoer(string Naam, string Code, string Kleur);

/// <param name="HuidigeWeekMinuten">De weekregeling die vandaag geldt, of null als er (nog) geen geldt.</param>
public record KlantItem(int Id, string Naam, string Code, string Kleur, bool Gearchiveerd, int? HuidigeWeekMinuten);

public record ProjectItem(int Id, int KlantId, string Naam, bool Gearchiveerd);

public record WeekregelingItem(int Id, int KlantId, DateOnly GeldigVanaf, int WeekMinuten, Werkdagen Werkdagen, int DagMinuten);

public class KlantDienst(IDbContextFactory<TimesheetDbContext> contextFactory, TimeProvider klok, IHuidigeGebruiker huidigeGebruiker)
{
    private const string KlantBestaatNiet = "Deze klant bestaat niet (meer).";
    private const string ProjectBestaatNiet = "Dit project bestaat niet (meer).";
    private const string KlantNietOpgeslagen = "De klant kon niet opgeslagen worden: naam of code is intussen al in gebruik.";
    private const string WeekregelingNietOpgeslagen = "De weekregeling kon niet opgeslagen worden: er bestaat intussen al een regeling op die datum.";
    private const string ProjectNietOpgeslagen = "Het project kon niet opgeslagen worden: de naam is intussen al in gebruik.";

    private const string WeekregelingBestaatNiet = "Deze weekregeling bestaat niet (meer).";

    public async Task<IReadOnlyList<KlantItem>> LijstAsync(bool inclusiefGearchiveerd = false)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return await NaarItemsAsync((await EigenKlantenAsync(db))
            .Where(k => inclusiefGearchiveerd || !k.Gearchiveerd)
            .OrderBy(k => k.Naam));
    }

    /// <summary>Klanten met de weekuren die vandaag gelden, berekend door de rekenregels.</summary>
    private async Task<List<KlantItem>> NaarItemsAsync(IQueryable<Klant> klanten)
    {
        var vandaag = klok.Vandaag();
        var rijen = await klanten
            .Select(k => new
            {
                k.Id, k.Naam, k.Code, k.Kleur, k.Gearchiveerd,
                Regelingen = k.Weekregelingen.Select(w => new WeekregelingPeriode(w.GeldigVanaf, w.WeekMinuten, w.Werkdagen)).ToList(),
            })
            .ToListAsync();
        return rijen
            .Select(k => new KlantItem(k.Id, k.Naam, k.Code, k.Kleur, k.Gearchiveerd,
                TePresterenBerekening.GeldendeWeekMinuten(k.Regelingen, vandaag)))
            .ToList();
    }

    public async Task<Resultaat> ArchiverenAsync(int id, bool gearchiveerd)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var klant = await EigenKlantAsync(db, id);
        if (klant is null)
            return Resultaat.Mislukt([KlantBestaatNiet]);

        klant.Gearchiveerd = gearchiveerd;
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    public async Task<KlantItem?> OphalenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return (await NaarItemsAsync((await EigenKlantenAsync(db)).Where(k => k.Id == id))).SingleOrDefault();
    }

    /// <summary>De klanten van de huidige gebruiker; een klant van iemand anders bestaat voor deze dienst niet.</summary>
    private async Task<IQueryable<Klant>> EigenKlantenAsync(TimesheetDbContext db)
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();
        return db.Klanten.Where(k => k.GebruikerId == gebruikerId);
    }

    private async Task<Klant?> EigenKlantAsync(TimesheetDbContext db, int id) =>
        await (await EigenKlantenAsync(db)).SingleOrDefaultAsync(k => k.Id == id);

    /// <summary>De projecten van de klanten van de huidige gebruiker; een project hangt via zijn klant aan een gebruiker.</summary>
    private async Task<IQueryable<Project>> EigenProjectenAsync(TimesheetDbContext db)
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();
        return db.Projecten.Where(p => p.Klant.GebruikerId == gebruikerId);
    }

    private async Task<Project?> EigenProjectAsync(TimesheetDbContext db, int projectId) =>
        await (await EigenProjectenAsync(db)).SingleOrDefaultAsync(p => p.Id == projectId);

    /// <summary>De weekregelingen van de klanten van de huidige gebruiker.</summary>
    private async Task<IQueryable<Weekregeling>> EigenWeekregelingenAsync(TimesheetDbContext db)
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();
        return db.Weekregelingen.Where(w => w.Klant.GebruikerId == gebruikerId);
    }

    private async Task<Weekregeling?> EigenWeekregelingAsync(TimesheetDbContext db, int id) =>
        await (await EigenWeekregelingenAsync(db)).SingleOrDefaultAsync(w => w.Id == id);

    public async Task<Resultaat<int>> AanmakenAsync(KlantInvoer invoer)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var genormaliseerd = Normaliseer(invoer);
        var fouten = await ValideerAsync(db, genormaliseerd, bestaandeId: null);
        if (fouten.Count > 0)
            return Resultaat<int>.Mislukt(fouten);

        var klant = new Klant { Naam = genormaliseerd.Naam, Code = genormaliseerd.Code, Kleur = genormaliseerd.Kleur, GebruikerId = await huidigeGebruiker.IdAsync() };
        db.Klanten.Add(klant);
        if (await OpslaanAsync(db) is { } fout)
            return Resultaat<int>.Mislukt([fout]);
        return Resultaat<int>.Ok(klant.Id);
    }

    public async Task<Resultaat> AanpassenAsync(int id, KlantInvoer invoer)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var klant = await EigenKlantAsync(db, id);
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
        var klant = await EigenKlantAsync(db, id);
        if (klant is null)
            return Resultaat.Mislukt([KlantBestaatNiet]);

        var fouten = new List<string>();
        var aantalProjecten = await db.Projecten.CountAsync(p => p.KlantId == id);
        if (aantalProjecten > 0)
            fouten.Add($"Deze klant heeft nog {aantalProjecten} project(en) en kan niet verwijderd worden. Archiveer de klant in de plaats.");
        var aantalRegelingen = await db.Weekregelingen.CountAsync(w => w.KlantId == id);
        if (aantalRegelingen > 0)
            fouten.Add($"Deze klant heeft nog {aantalRegelingen} weekregeling(en) en kan niet verwijderd worden. Archiveer de klant in de plaats.");
        var aantalAfwezigheden = await db.Afwezigheden.CountAsync(a => a.KlantId == id);
        if (aantalAfwezigheden > 0)
            fouten.Add($"Deze klant is aangeduid bij {aantalAfwezigheden} {(aantalAfwezigheden == 1 ? "afwezigheid" : "afwezigheden")} (opleiding) en kan niet verwijderd worden. Archiveer de klant in de plaats.");
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        db.Klanten.Remove(klant);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>Verwijdert een project, alleen zolang er geen registraties op staan (anders: archiveren).</summary>
    public async Task<Resultaat> ProjectVerwijderenAsync(int projectId)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var project = await EigenProjectAsync(db, projectId);
        if (project is null)
            return Resultaat.Mislukt([ProjectBestaatNiet]);

        var aantalRegistraties = await db.Registraties.CountAsync(r => r.ProjectId == projectId);
        if (aantalRegistraties > 0)
            return Resultaat.Mislukt([
                $"Dit project heeft {aantalRegistraties} registratie(s) en kan niet verwijderd worden. Archiveer het project in de plaats."
            ]);

        db.Projecten.Remove(project);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    public async Task<IReadOnlyList<ProjectItem>> ProjectenAsync(int klantId, bool inclusiefGearchiveerd = false)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return await (await EigenProjectenAsync(db))
            .Where(p => p.KlantId == klantId && (inclusiefGearchiveerd || !p.Gearchiveerd))
            .OrderBy(p => p.Naam)
            .Select(p => new ProjectItem(p.Id, p.KlantId, p.Naam, p.Gearchiveerd))
            .ToListAsync();
    }

    public async Task<Resultaat<int>> ProjectToevoegenAsync(int klantId, string naam)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        if (await EigenKlantAsync(db, klantId) is null)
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
        var project = await EigenProjectAsync(db, projectId);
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
        var project = await EigenProjectAsync(db, projectId);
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

    public async Task<IReadOnlyList<WeekregelingItem>> WeekregelingenAsync(int klantId)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var regelingen = await (await EigenWeekregelingenAsync(db))
            .Where(w => w.KlantId == klantId)
            .OrderBy(w => w.GeldigVanaf)
            .ToListAsync();
        return regelingen
            .Select(w => new WeekregelingItem(w.Id, w.KlantId, w.GeldigVanaf, w.WeekMinuten, w.Werkdagen,
                TePresterenBerekening.DagMinuten(w.WeekMinuten, w.Werkdagen)))
            .ToList();
    }

    /// <param name="weekuren">Uren per week als decimaal getal (bv. 37,5); bewaard in hele minuten.</param>
    /// <param name="werkdagen">De weekdagen waarop gewerkt wordt; standaard maandag tot vrijdag.</param>
    public async Task<Resultaat<int>> WeekregelingToevoegenAsync(
        int klantId, DateOnly geldigVanaf, decimal weekuren, Werkdagen werkdagen = Werkdagen.MaandagTotVrijdag)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        if (await EigenKlantAsync(db, klantId) is null)
            return Resultaat<int>.Mislukt([KlantBestaatNiet]);

        var fouten = await ValideerWeekregelingAsync(db, klantId, geldigVanaf, weekuren, werkdagen, bestaandeId: null);
        if (fouten.Count > 0)
            return Resultaat<int>.Mislukt(fouten);

        var regeling = new Weekregeling
        {
            KlantId = klantId, GeldigVanaf = geldigVanaf, WeekMinuten = Weekuren.NaarMinuten(weekuren), Werkdagen = werkdagen,
        };
        db.Weekregelingen.Add(regeling);
        if (await OpslaanAsync(db, WeekregelingNietOpgeslagen) is { } fout)
            return Resultaat<int>.Mislukt([fout]);
        return Resultaat<int>.Ok(regeling.Id);
    }

    public async Task<Resultaat> WeekregelingAanpassenAsync(
        int id, DateOnly geldigVanaf, decimal weekuren, Werkdagen werkdagen)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var regeling = await EigenWeekregelingAsync(db, id);
        if (regeling is null)
            return Resultaat.Mislukt([WeekregelingBestaatNiet]);

        var fouten = await ValideerWeekregelingAsync(db, regeling.KlantId, geldigVanaf, weekuren, werkdagen, bestaandeId: id);
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        regeling.GeldigVanaf = geldigVanaf;
        regeling.WeekMinuten = Weekuren.NaarMinuten(weekuren);
        regeling.Werkdagen = werkdagen;
        if (await OpslaanAsync(db, WeekregelingNietOpgeslagen) is { } fout)
            return Resultaat.Mislukt([fout]);
        return Resultaat.Ok();
    }

    public async Task<Resultaat> WeekregelingVerwijderenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var regeling = await EigenWeekregelingAsync(db, id);
        if (regeling is null)
            return Resultaat.Mislukt([WeekregelingBestaatNiet]);

        db.Weekregelingen.Remove(regeling);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    private static async Task<List<string>> ValideerWeekregelingAsync(
        TimesheetDbContext db, int klantId, DateOnly geldigVanaf, decimal weekuren, Werkdagen werkdagen, int? bestaandeId)
    {
        var fouten = new List<string>();
        if (weekuren < 0 || weekuren > KlantRegels.MaxWeekuren)
            fouten.Add($"De weekuren moeten tussen 0 en {KlantRegels.MaxWeekuren} liggen.");
        if (WerkdagenRegels.Aantal(werkdagen) == 0)
            fouten.Add("Kies minstens één werkdag.");
        if (await db.Weekregelingen.AnyAsync(w => w.KlantId == klantId && w.GeldigVanaf == geldigVanaf && w.Id != bestaandeId))
            fouten.Add($"Er bestaat al een weekregeling vanaf {Tijdsweergave.Datum(geldigVanaf)}.");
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

    private async Task<List<string>> ValideerAsync(TimesheetDbContext db, KlantInvoer invoer, int? bestaandeId)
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

        var eigenKlanten = await EigenKlantenAsync(db);
        if (await eigenKlanten.AnyAsync(k => k.Naam == invoer.Naam && k.Id != bestaandeId))
            fouten.Add($"Er bestaat al een klant met naam '{invoer.Naam}'.");
        if (await eigenKlanten.AnyAsync(k => k.Code == invoer.Code && k.Id != bestaandeId))
            fouten.Add($"Er bestaat al een klant met klantcode '{invoer.Code}'.");

        return fouten;
    }
}
