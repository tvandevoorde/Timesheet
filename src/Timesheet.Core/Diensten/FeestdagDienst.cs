using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Feestdagen;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

public record FeestdagItem(int Id, DateOnly Datum, string Naam);

public class FeestdagDienst(IDbContextFactory<TimesheetDbContext> contextFactory)
{
    private const string FeestdagBestaatNiet = "Deze feestdag bestaat niet (meer).";
    private const string FeestdagNietOpgeslagen = "De feestdag kon niet opgeslagen worden: er staat intussen al een feestdag op die datum.";

    /// <summary>De feestdagen van een jaar, gesorteerd op datum; genereert de Belgische feestdagen bij het eerste gebruik van het jaar.</summary>
    public async Task<IReadOnlyList<FeestdagItem>> VanJaarAsync(int jaar)
    {
        if (!FeestdagGeneratie.IsGeldigJaar(jaar))
            return [];
        await using var db = await contextFactory.CreateDbContextAsync();
        await FeestdagGeneratie.ZorgVoorJaarAsync(db, jaar);
        var van = new DateOnly(jaar, 1, 1);
        var tot = new DateOnly(jaar, 12, 31);
        return await db.Feestdagen
            .Where(f => f.Datum >= van && f.Datum <= tot)
            .OrderBy(f => f.Datum)
            .Select(f => new FeestdagItem(f.Id, f.Datum, f.Naam))
            .ToListAsync();
    }

    public async Task<Resultaat<int>> ToevoegenAsync(DateOnly datum, string naam)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        await FeestdagGeneratie.ZorgVoorJaarAsync(db, datum.Year);

        naam = (naam ?? "").Trim();
        var fouten = await ValideerAsync(db, datum, naam, bestaandeId: null);
        if (fouten.Count > 0)
            return Resultaat<int>.Mislukt(fouten);

        var feestdag = new Feestdag { Datum = datum, Naam = naam };
        db.Feestdagen.Add(feestdag);
        if (!await OpslaanAsync(db))
            return Resultaat<int>.Mislukt([FeestdagNietOpgeslagen]);
        return Resultaat<int>.Ok(feestdag.Id, await WaarschuwingenAsync(db, datum));
    }

    /// <summary>
    /// Wat er op de dag van een nieuwe feestdag al staat (plan.md §5.3): dat blijft bestaan, maar de te presteren uren worden 0.
    /// Afwezigheden volgen in ticket 06.
    /// </summary>
    private static async Task<List<string>> WaarschuwingenAsync(TimesheetDbContext db, DateOnly datum)
    {
        var registraties = (await db.Registraties
                .Where(r => r.Datum == datum)
                .Select(r => new { r.Start, r.Stop, r.Omschrijving, KlantCode = r.Project.Klant.Code })
                .ToListAsync())
            .OrderBy(r => r.Start)
            .Select(r => $"{r.KlantCode} {Tijdsweergave.Tijd(r.Start)}–{Tijdsweergave.Tijd(r.Stop)} {r.Omschrijving}")
            .ToList();
        if (registraties.Count == 0)
            return [];
        return [
            $"Op {Tijdsweergave.Datum(datum)} staan al registraties: {string.Join("; ", registraties)}. " +
            "Die blijven bestaan en tellen mee als gepresteerde uren; er zijn die dag geen te presteren uren meer."
        ];
    }

    public async Task<Resultaat> AanpassenAsync(int id, DateOnly datum, string naam)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        await FeestdagGeneratie.ZorgVoorJaarAsync(db, datum.Year);
        var feestdag = await db.Feestdagen.FindAsync(id);
        if (feestdag is null)
            return Resultaat.Mislukt([FeestdagBestaatNiet]);

        naam = (naam ?? "").Trim();
        var fouten = await ValideerAsync(db, datum, naam, bestaandeId: id);
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        var verplaatst = feestdag.Datum != datum;
        feestdag.Datum = datum;
        feestdag.Naam = naam;
        if (!await OpslaanAsync(db))
            return Resultaat.Mislukt([FeestdagNietOpgeslagen]);
        return verplaatst ? Resultaat.Ok(await WaarschuwingenAsync(db, datum)) : Resultaat.Ok();
    }

    public async Task<Resultaat> VerwijderenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var feestdag = await db.Feestdagen.FindAsync(id);
        if (feestdag is null)
            return Resultaat.Mislukt([FeestdagBestaatNiet]);

        db.Feestdagen.Remove(feestdag);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>Zet de wettelijke Belgische feestdagen van het jaar terug die ontbreken; geeft het aantal toegevoegde terug.</summary>
    public async Task<Resultaat<int>> BelgischeOpnieuwToevoegenAsync(int jaar)
    {
        if (!FeestdagGeneratie.IsGeldigJaar(jaar))
            return Resultaat<int>.Mislukt([$"{jaar} is geen geldig jaar."]);
        await using var db = await contextFactory.CreateDbContextAsync();
        await FeestdagGeneratie.ZorgVoorJaarAsync(db, jaar);

        var aantal = await FeestdagGeneratie.OntbrekendeToevoegenAsync(db, jaar);
        if (!await OpslaanAsync(db))
            return Resultaat<int>.Mislukt([FeestdagNietOpgeslagen]);
        return Resultaat<int>.Ok(aantal);
    }

    private static async Task<List<string>> ValideerAsync(TimesheetDbContext db, DateOnly datum, string naam, int? bestaandeId)
    {
        var fouten = new List<string>();
        if (naam.Length == 0)
            fouten.Add("De naam van de feestdag is verplicht.");
        else if (naam.Length > Feestdag.MaxNaamLengte)
            fouten.Add($"De naam van de feestdag mag maximaal {Feestdag.MaxNaamLengte} tekens lang zijn.");

        var andere = await db.Feestdagen
            .Where(f => f.Datum == datum && f.Id != bestaandeId)
            .Select(f => f.Naam)
            .FirstOrDefaultAsync();
        if (andere is not null)
            fouten.Add($"Op {Tijdsweergave.Datum(datum)} staat al een feestdag: {andere}.");
        return fouten;
    }

    /// <summary>Slaat op; een botsing op de unieke datum (gelijktijdige wijziging) geeft false in plaats van een exception.</summary>
    private static async Task<bool> OpslaanAsync(TimesheetDbContext db)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }
}
