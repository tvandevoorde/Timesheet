using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

/// <summary>Invoer van een registratie; null-velden zijn niet ingevuld en worden door de validatie geweigerd.</summary>
public record RegistratieInvoer(int? KlantId, int? ProjectId, DateOnly Datum, TimeOnly? Start, TimeOnly? Stop, string? Omschrijving);

public record RegistratieItem(
    int Id, int KlantId, string KlantCode, string KlantKleur, int ProjectId, string ProjectNaam,
    DateOnly Datum, TimeOnly Start, TimeOnly Stop, string Omschrijving, int DuurMinuten);

public class RegistratieDienst(IDbContextFactory<TimesheetDbContext> contextFactory)
{
    private const string RegistratieBestaatNiet = "Deze registratie bestaat niet (meer).";

    public async Task<IReadOnlyList<RegistratieItem>> VanDagAsync(DateOnly datum)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var registraties = await db.Registraties
            .Where(r => r.Datum == datum)
            .Select(r => new RegistratieItem(
                r.Id, r.Project.KlantId, r.Project.Klant.Code, r.Project.Klant.Kleur, r.ProjectId, r.Project.Naam,
                r.Datum, r.Start, r.Stop, r.Omschrijving, 0))
            .ToListAsync();
        return registraties
            .OrderBy(r => r.Start)
            .Select(r => r with { DuurMinuten = RegistratieRegels.DuurMinuten(r.Start, r.Stop) })
            .ToList();
    }

    public async Task<Resultaat<int>> ToevoegenAsync(RegistratieInvoer invoer)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var fouten = await ValideerAsync(db, invoer, bestaande: null);
        if (fouten.Count > 0)
            return Resultaat<int>.Mislukt(fouten);

        var registratie = new Registratie
        {
            ProjectId = invoer.ProjectId!.Value,
            Datum = invoer.Datum,
            Start = invoer.Start!.Value,
            Stop = invoer.Stop!.Value,
            Omschrijving = invoer.Omschrijving!.Trim(),
        };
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

        registratie.ProjectId = invoer.ProjectId!.Value;
        registratie.Datum = invoer.Datum;
        registratie.Start = invoer.Start!.Value;
        registratie.Stop = invoer.Stop!.Value;
        registratie.Omschrijving = invoer.Omschrijving!.Trim();
        await db.SaveChangesAsync();
        return Resultaat.Ok();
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

    /// <summary>Validatieregels uit plan.md §5.1 (de regels rond afwezigheden volgen in latere tickets).</summary>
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
}
