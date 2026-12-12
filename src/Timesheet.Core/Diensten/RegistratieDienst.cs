using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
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

/// <summary>Een klant of project zoals het in de keuzelijst van het registratiescherm staat.</summary>
public record KlantKeuze(int Id, string Code, string Naam);

public record ProjectKeuze(int Id, string Naam);

public class RegistratieDienst(IDbContextFactory<TimesheetDbContext> contextFactory)
{
    private const string RegistratieBestaatNiet = "Deze registratie bestaat niet (meer).";

    /// <summary>De registraties van een dag; de feestdagen van dat jaar worden daarbij gegenereerd als dat nog niet gebeurd is.</summary>
    public async Task<IReadOnlyList<RegistratieItem>> VanDagAsync(DateOnly datum)
    {
        _ = await FeestdagGeneratie.InPeriodeAsync(contextFactory, datum, datum);

        await using var db = await contextFactory.CreateDbContextAsync();
        var registraties = await db.Registraties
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
        return await db.Klanten
            .Where(k => !k.Gearchiveerd || k.Id == huidigeKlantId)
            .OrderBy(k => k.Code)
            .Select(k => new KlantKeuze(k.Id, k.Code, k.Naam))
            .ToListAsync();
    }

    /// <summary>De actieve projecten van een klant; bij het aanpassen ook het (eventueel gearchiveerde) project van de registratie.</summary>
    public async Task<IReadOnlyList<ProjectKeuze>> KiesbareProjectenAsync(int klantId, int? registratieId = null)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var huidigProjectId = (await HuidigProjectVanAsync(db, registratieId))?.ProjectId;
        return await db.Projecten
            .Where(p => p.KlantId == klantId && ((!p.Gearchiveerd && !p.Klant.Gearchiveerd) || p.Id == huidigProjectId))
            .OrderBy(p => p.Naam)
            .Select(p => new ProjectKeuze(p.Id, p.Naam))
            .ToListAsync();
    }

    private static async Task<(int ProjectId, int KlantId)?> HuidigProjectVanAsync(TimesheetDbContext db, int? registratieId)
    {
        if (registratieId is null)
            return null;
        var project = await db.Registraties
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
        var registratie = await db.Registraties.FindAsync(id);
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
        var registratie = await db.Registraties.FindAsync(id);
        if (registratie is null)
            return Resultaat.Mislukt([RegistratieBestaatNiet]);

        db.Registraties.Remove(registratie);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>Validatieregels uit plan.md §5.1 (de regels rond daghelften volgen in ticket 07).</summary>
    private static async Task<List<string>> ValideerAsync(TimesheetDbContext db, RegistratieInvoer invoer, Registratie? bestaande)
    {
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
                .Where(p => p.Id == projectId)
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

        var afwezigheden = (await DagInhoud.AfwezighedenAsync(db, [invoer.Datum])).GetValueOrDefault(invoer.Datum) ?? [];
        var grens = await InstellingenDienst.DaghelftGrensAsync(db);
        if (AfwezigheidFout(invoer, afwezigheden, grens) is { } afwezigheidFout)
            fouten.Add(afwezigheidFout);

        if (fouten.Count > 0)
            return fouten;

        var nieuweStart = invoer.Start!.Value;
        var nieuweStop = invoer.Stop!.Value;
        var andere = await db.Registraties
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
        var datum = Tijdsweergave.Datum(invoer.Datum);
        if (afwezigheden.Count == 0)
            return null;
        if (AfwezigheidRegels.HeleDagAfwezig(afwezigheden.Select(a => a.Deel)))
            return $"Op {datum} ben je de hele dag afwezig ({string.Join("; ", afwezigheden.Select(Afwezigheidsweergave.Naam))}); " +
                   "daarop kunnen geen registraties ingevoerd worden.";
        if (invoer is not { Start: { } start, Stop: { } stop })
            return null;

        var afwezigheid = afwezigheden.Single();
        if (AfwezigheidRegels.RegistratieToegestaan([afwezigheid.Deel], start, stop, grens))
            return null;
        var naam = Afwezigheidsweergave.Naam(afwezigheid.Soort);
        return afwezigheid.Deel == AfwezigheidDeel.Voormiddag
            ? $"Op {datum} ben je in de voormiddag afwezig ({naam}); een registratie moet om of na {Tijdsweergave.Tijd(grens)} starten."
            : $"Op {datum} ben je in de namiddag afwezig ({naam}); een registratie moet om of vóór {Tijdsweergave.Tijd(grens)} eindigen.";
    }
}
