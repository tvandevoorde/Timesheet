using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;
using Timesheet.Core.Feestdagen;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

/// <summary>Invoer van een registratie; null-velden zijn niet ingevuld en worden door de validatie geweigerd.</summary>
public record RegistratieInvoer(int? KlantId, int? ProjectId, DateOnly Datum, TimeOnly? Start, TimeOnly? Stop, string? Omschrijving);

public record RegistratieItem(
    int Id, int KlantId, string KlantCode, string KlantKleur, int ProjectId, string ProjectNaam,
    DateOnly Datum, TimeOnly Start, TimeOnly Stop, string Omschrijving)
{
    public int DuurMinuten => RegistratieRegels.DuurMinuten(Start, Stop);
}

/// <summary>Een klant of project zoals het in een keuzelijst staat.</summary>
/// <param name="Gearchiveerd">Kan alleen bij de eigen, intussen gearchiveerde klant van wat aangepast wordt.</param>
public record KlantKeuze(int Id, string Code, string Naam, bool Gearchiveerd = false);

public record ProjectKeuze(int Id, string Naam);

public class RegistratieDienst(IDbContextFactory<TimesheetDbContext> contextFactory, IHuidigeGebruiker huidigeGebruiker)
{
    private const string RegistratieBestaatNiet = "Deze registratie bestaat niet (meer).";

    /// <summary>De registraties van een dag; de feestdagen van dat jaar worden daarbij gegenereerd als dat nog niet gebeurd is.</summary>
    public async Task<IReadOnlyList<RegistratieItem>> VanDagAsync(DateOnly datum)
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();
        _ = await FeestdagGeneratie.InPeriodeAsync(contextFactory, gebruikerId, datum, datum);

        await using var db = await contextFactory.CreateDbContextAsync();
        var registraties = await EigenRegistraties(db, gebruikerId)
            .Where(r => r.Datum == datum)
            .Select(r => new RegistratieItem(
                r.Id, r.Project.KlantId, r.Project.Klant.Code, r.Project.Klant.Kleur, r.ProjectId, r.Project.Naam,
                r.Datum, r.Start, r.Stop, r.Omschrijving))
            .ToListAsync();
        return registraties.OrderBy(r => r.Start).ToList();
    }

    /// <summary>
    /// De actieve klanten; bij het aanpassen van een registratie ook haar (eventueel gearchiveerde) klant,
    /// want een bestaande registratie blijft aanpasbaar.
    /// </summary>
    public async Task<IReadOnlyList<KlantKeuze>> KiesbareKlantenAsync(int? registratieId = null)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var huidigeKlantId = await HuidigProjectVanAsync(db, registratieId) is { } project ? project.KlantId : (int?)null;
        var gebruikerId = await huidigeGebruiker.IdAsync();
        return await db.Klanten
            .Where(k => k.GebruikerId == gebruikerId && (!k.Gearchiveerd || k.Id == huidigeKlantId))
            .OrderBy(k => k.Code)
            .Select(k => new KlantKeuze(k.Id, k.Code, k.Naam, k.Gearchiveerd))
            .ToListAsync();
    }

    /// <summary>De actieve projecten van een klant; bij het aanpassen ook het (eventueel gearchiveerde) project van de registratie.</summary>
    public async Task<IReadOnlyList<ProjectKeuze>> KiesbareProjectenAsync(int klantId, int? registratieId = null)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var huidigProjectId = (await HuidigProjectVanAsync(db, registratieId))?.ProjectId;
        var gebruikerId = await huidigeGebruiker.IdAsync();
        return await db.Projecten
            .Where(p => p.KlantId == klantId && p.Klant.GebruikerId == gebruikerId
                && ((!p.Gearchiveerd && !p.Klant.Gearchiveerd) || p.Id == huidigProjectId))
            .OrderBy(p => p.Naam)
            .Select(p => new ProjectKeuze(p.Id, p.Naam))
            .ToListAsync();
    }

    private async Task<(int ProjectId, int KlantId)?> HuidigProjectVanAsync(TimesheetDbContext db, int? registratieId)
    {
        if (registratieId is null)
            return null;
        var project = await EigenRegistraties(db, await huidigeGebruiker.IdAsync())
            .Where(r => r.Id == registratieId)
            .Select(r => new { r.ProjectId, r.Project.KlantId })
            .SingleOrDefaultAsync();
        return project is null ? null : (project.ProjectId, project.KlantId);
    }

    public async Task<Resultaat<int>> ToevoegenAsync(RegistratieInvoer invoer)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var fouten = await ValideerAsync(db, invoer, bestaande: null);
        if (fouten.Count > 0)
            return Resultaat<int>.Mislukt(fouten);

        var registratie = new Registratie { Omschrijving = "" };
        Overnemen(registratie, invoer);
        db.Registraties.Add(registratie);
        await db.SaveChangesAsync();
        return Resultaat<int>.Ok(registratie.Id);
    }

    public async Task<Resultaat> AanpassenAsync(int id, RegistratieInvoer invoer)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var registratie = await EigenRegistratieAsync(db, id);
        if (registratie is null)
            return Resultaat.Mislukt([RegistratieBestaatNiet]);

        var fouten = await ValideerAsync(db, invoer, bestaande: registratie);
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        Overnemen(registratie, invoer);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>Neemt een gevalideerde invoer over in de entiteit.</summary>
    private static void Overnemen(Registratie registratie, RegistratieInvoer invoer)
    {
        registratie.ProjectId = invoer.ProjectId!.Value;
        registratie.Datum = invoer.Datum;
        registratie.Start = invoer.Start!.Value;
        registratie.Stop = invoer.Stop!.Value;
        registratie.Omschrijving = invoer.Omschrijving!.Trim();
    }

    public async Task<Resultaat> VerwijderenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var registratie = await EigenRegistratieAsync(db, id);
        if (registratie is null)
            return Resultaat.Mislukt([RegistratieBestaatNiet]);

        db.Registraties.Remove(registratie);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>De registraties van de huidige gebruiker; een registratie hangt via de klant van haar project aan een gebruiker.</summary>
    private static IQueryable<Registratie> EigenRegistraties(TimesheetDbContext db, int gebruikerId) =>
        db.Registraties.Where(r => r.Project.Klant.GebruikerId == gebruikerId);

    /// <summary>Een eigen registratie, of null als ze niet bestaat of van een andere gebruiker is.</summary>
    private async Task<Registratie?> EigenRegistratieAsync(TimesheetDbContext db, int id) =>
        await EigenRegistraties(db, await huidigeGebruiker.IdAsync()).SingleOrDefaultAsync(r => r.Id == id);

    /// <summary>De eigen afwezigheden op een dag, voormiddag vóór namiddag; die van een collega beperken je registraties niet.</summary>
    private static async Task<List<DagAfwezigheid>> EigenAfwezighedenOpAsync(TimesheetDbContext db, int gebruikerId, DateOnly datum)
    {
        var afwezigheden = await db.Afwezigheden
            .Where(a => a.Datum == datum && a.GebruikerId == gebruikerId)
            .Select(a => new { a.Soort, a.Deel })
            .ToListAsync();
        return afwezigheden.OrderBy(a => a.Deel).Select(a => new DagAfwezigheid(a.Soort, a.Deel)).ToList();
    }

    /// <summary>Validatieregels uit plan.md §5.1, binnen de gegevens van de huidige gebruiker.</summary>
    private async Task<List<string>> ValideerAsync(TimesheetDbContext db, RegistratieInvoer invoer, Registratie? bestaande)
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();

        var fouten = new List<string>();

        if (invoer.KlantId is null)
            fouten.Add("Kies een klant.");
        if (invoer.ProjectId is null)
            fouten.Add("Kies een project.");
        if (invoer.Start is null)
            fouten.Add("Het startuur is verplicht.");
        if (invoer.Stop is null)
            fouten.Add("Het stopuur is verplicht.");
        var omschrijving = invoer.Omschrijving?.Trim() ?? "";
        if (omschrijving.Length == 0)
            fouten.Add("De omschrijving is verplicht.");
        else if (omschrijving.Length > RegistratieRegels.MaxOmschrijvingLengte)
            fouten.Add($"De omschrijving mag maximaal {RegistratieRegels.MaxOmschrijvingLengte} tekens lang zijn.");

        if (invoer is { Start: { } start, Stop: { } stop })
        {
            if (!RegistratieRegels.OpTijdStap(start) || !RegistratieRegels.OpTijdStap(stop))
                fouten.Add($"Start- en stopuur moeten op een veelvoud van {RegistratieRegels.TijdStapMinuten} minuten liggen.");
            if (stop <= start)
                fouten.Add("Het stopuur moet na het startuur liggen (een registratie loopt niet over middernacht).");
        }

        if (invoer is { KlantId: { } klantId, ProjectId: { } projectId })
        {
            var project = await db.Projecten
                .Where(p => p.Id == projectId && p.Klant.GebruikerId == gebruikerId)
                .Select(p => new { p.KlantId, p.Gearchiveerd, KlantGearchiveerd = p.Klant.Gearchiveerd })
                .SingleOrDefaultAsync();
            if (project is null)
                fouten.Add("Dit project bestaat niet (meer).");
            else if (project.KlantId != klantId)
                fouten.Add("Het gekozen project hoort niet bij de gekozen klant.");
            else if (bestaande?.ProjectId != projectId)
            {
                // Een bestaande registratie op een gearchiveerd project blijft aanpasbaar zolang het project niet wijzigt.
                if (project.KlantGearchiveerd)
                    fouten.Add("Deze klant is gearchiveerd; kies een actieve klant.");
                else if (project.Gearchiveerd)
                    fouten.Add("Dit project is gearchiveerd; kies een actief project.");
            }
        }

        var afwezigheden = await EigenAfwezighedenOpAsync(db, gebruikerId, invoer.Datum);
        var grens = await InstellingenDienst.DaghelftGrensAsync(db, gebruikerId);
        if (AfwezigheidFout(invoer, afwezigheden, grens) is { } afwezigheidFout)
            fouten.Add(afwezigheidFout);

        if (fouten.Count > 0)
            return fouten;

        var nieuweStart = invoer.Start!.Value;
        var nieuweStop = invoer.Stop!.Value;
        var andere = await EigenRegistraties(db, gebruikerId)
            .Where(r => r.Datum == invoer.Datum && r.Id != (bestaande == null ? 0 : bestaande.Id))
            .Select(r => new { r.Start, r.Stop, KlantCode = r.Project.Klant.Code })
            .ToListAsync();
        foreach (var r in andere.Where(r => RegistratieRegels.Overlappen(nieuweStart, nieuweStop, r.Start, r.Stop)).OrderBy(r => r.Start))
            fouten.Add($"Deze registratie overlapt met {r.KlantCode} {Tijdsweergave.Tijd(r.Start)}–{Tijdsweergave.Tijd(r.Stop)}.");

        return fouten;
    }

    /// <summary>De regels rond afwezigheden uit plan.md §5.1, of null als de registratie die dag mag.</summary>
    private static string? AfwezigheidFout(RegistratieInvoer invoer, IReadOnlyList<DagAfwezigheid> afwezigheden, TimeOnly grens)
    {
        var delen = afwezigheden.Select(a => a.Deel).ToList();
        var toegestaan = invoer is { Start: { } start, Stop: { } stop }
            ? AfwezigheidRegels.RegistratieToegestaan(delen, start, stop, grens)
            : !AfwezigheidRegels.HeleDagAfwezig(delen);
        return toegestaan ? null : Afwezigheidsweergave.Registratiebeperking(Tijdsweergave.Datum(invoer.Datum), afwezigheden, grens);
    }
}
