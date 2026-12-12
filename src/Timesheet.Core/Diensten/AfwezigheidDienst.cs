using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Feestdagen;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

/// <summary>Invoer van een afwezigheid voor een hele dag: één dag (van = tot) of een periode.</summary>
public record AfwezigheidInvoer(AfwezigheidSoort? Soort, DateOnly Van, DateOnly Tot);

public record AfwezigheidItem(int Id, DateOnly Datum, AfwezigheidSoort Soort, AfwezigheidDeel Deel);

/// <summary>Een dag uit een periode waarop geen afwezigheid aangemaakt is, met de reden (weekend of feestdag).</summary>
public record OvergeslagenDag(DateOnly Datum, string Reden);

public record AfwezigheidToevoeging(IReadOnlyList<DateOnly> Aangemaakt, IReadOnlyList<OvergeslagenDag> Overgeslagen);

public record AfwezigheidTotaal(AfwezigheidSoort Soort, decimal Dagen);

public class AfwezigheidDienst(IDbContextFactory<TimesheetDbContext> contextFactory)
{
    /// <summary>De reden van een overgeslagen dag op zaterdag of zondag; bij een feestdag is de reden de naam van de feestdag.</summary>
    public const string Weekend = "weekend";

    private const string SoortVerplicht = "Kies een soort afwezigheid.";
    private const string AfwezigheidBestaatNiet = "Deze afwezigheid bestaat niet (meer).";
    private const string AfwezigheidNietOpgeslagen = "De afwezigheid kon niet opgeslagen worden: er staat intussen al een afwezigheid op die dag.";

    public async Task<Resultaat<AfwezigheidToevoeging>> ToevoegenAsync(AfwezigheidInvoer invoer)
    {
        var fouten = new List<string>();
        if (invoer.Soort is null)
            fouten.Add(SoortVerplicht);
        if (invoer.Tot < invoer.Van)
            fouten.Add("De datum tot mag niet vóór de datum van liggen.");
        else if (invoer.Tot.DayNumber - invoer.Van.DayNumber >= AfwezigheidRegels.MaxPeriodeDagen)
            fouten.Add($"Een periode mag hoogstens {AfwezigheidRegels.MaxPeriodeDagen} dagen lang zijn.");
        if (fouten.Count > 0)
            return Resultaat<AfwezigheidToevoeging>.Mislukt(fouten);

        var (dagen, overgeslagen) = await WerkdagenAsync(invoer.Van, invoer.Tot);
        if (invoer.Van == invoer.Tot && overgeslagen is [var losseDag])
            return Resultaat<AfwezigheidToevoeging>.Mislukt([GeenWerkdag(losseDag)]);
        if (dagen.Count == 0)
            return Resultaat<AfwezigheidToevoeging>.Mislukt(["Deze periode bevat geen werkdagen: weekends en feestdagen worden overgeslagen."]);

        await using var db = await contextFactory.CreateDbContextAsync();
        fouten = await ConflictenAsync(db, dagen, behalveId: null);
        if (fouten.Count > 0)
            return Resultaat<AfwezigheidToevoeging>.Mislukt(fouten);

        db.Afwezigheden.AddRange(dagen.Select(datum =>
            new Afwezigheid { Datum = datum, Soort = invoer.Soort!.Value, Deel = AfwezigheidDeel.HeleDag }));
        if (!await OpslaanAsync(db))
            return Resultaat<AfwezigheidToevoeging>.Mislukt([AfwezigheidNietOpgeslagen]);
        return Resultaat<AfwezigheidToevoeging>.Ok(new AfwezigheidToevoeging(dagen, overgeslagen));
    }

    /// <summary>Wijzigt soort en datum van één afwezigheid; dezelfde regels als bij een losse dag.</summary>
    public async Task<Resultaat> AanpassenAsync(int id, AfwezigheidSoort? soort, DateOnly datum)
    {
        if (soort is null)
            return Resultaat.Mislukt([SoortVerplicht]);
        var (_, overgeslagen) = await WerkdagenAsync(datum, datum);
        if (overgeslagen is [var geenWerkdag])
            return Resultaat.Mislukt([GeenWerkdag(geenWerkdag)]);

        await using var db = await contextFactory.CreateDbContextAsync();
        var afwezigheid = await db.Afwezigheden.FindAsync(id);
        if (afwezigheid is null)
            return Resultaat.Mislukt([AfwezigheidBestaatNiet]);

        var fouten = await ConflictenAsync(db, [datum], behalveId: id);
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        afwezigheid.Soort = soort.Value;
        afwezigheid.Datum = datum;
        if (!await OpslaanAsync(db))
            return Resultaat.Mislukt([AfwezigheidNietOpgeslagen]);
        return Resultaat.Ok();
    }

    public async Task<Resultaat> VerwijderenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var afwezigheid = await db.Afwezigheden.FindAsync(id);
        if (afwezigheid is null)
            return Resultaat.Mislukt([AfwezigheidBestaatNiet]);

        db.Afwezigheden.Remove(afwezigheid);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>Het aantal afwezige dagen per soort in een jaar (halve dag = 0,5), in de volgorde Ziekte, Verlof, Opleiding.</summary>
    public async Task<IReadOnlyList<AfwezigheidTotaal>> TotalenAsync(int jaar)
    {
        if (!Kalenderjaar.IsGeldig(jaar))
            return [];
        var van = Kalenderjaar.EersteDag(jaar);
        var tot = Kalenderjaar.LaatsteDag(jaar);
        await using var db = await contextFactory.CreateDbContextAsync();
        var afwezigheden = await db.Afwezigheden
            .Where(a => a.Datum >= van && a.Datum <= tot)
            .Select(a => new { a.Soort, a.Deel })
            .ToListAsync();
        return afwezigheden
            .GroupBy(a => a.Soort)
            .OrderBy(g => g.Key)
            .Select(g => new AfwezigheidTotaal(g.Key, g.Sum(a => AfwezigheidRegels.Dagen(a.Deel))))
            .ToList();
    }

    /// <summary>
    /// Dagen die al bezet zijn (plan.md §5.2): een andere afwezigheid, of registraties die er na een hele dag afwezigheid
    /// niet meer zouden mogen. Alles of niets: één bezette dag weigert de hele invoer.
    /// </summary>
    private static async Task<List<string>> ConflictenAsync(TimesheetDbContext db, IReadOnlyCollection<DateOnly> dagen, int? behalveId)
    {
        var fouten = new List<string>();
        var afwezigheden = await DagInhoud.AfwezighedenAsync(db, dagen, behalveId);
        if (afwezigheden.Count > 0)
            fouten.Add("Op deze dag(en) staat al een afwezigheid: " + string.Join("; ",
                afwezigheden.OrderBy(a => a.Key).Select(a => $"{DagInhoud.Dag(a.Key)} ({Afwezigheidsweergave.Naam(a.Value)})")) + ".");

        var registraties = await DagInhoud.RegistratiesAsync(db, dagen);
        if (registraties.Count > 0)
            fouten.Add("Op deze dag(en) staan registraties; verwijder of verplaats die eerst: " + string.Join("; ",
                registraties.OrderBy(r => r.Key).Select(r => $"{DagInhoud.Dag(r.Key)}: {string.Join(", ", r.Value)}")) + ".");
        return fouten;
    }

    /// <summary>Slaat op; een botsing op de unieke index (gelijktijdige wijziging) geeft false in plaats van een exception.</summary>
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

    /// <summary>Splitst een periode in werkdagen en overgeslagen dagen (weekend of feestdag, plan.md §5.2).</summary>
    private async Task<(List<DateOnly> Werkdagen, List<OvergeslagenDag> Overgeslagen)> WerkdagenAsync(DateOnly van, DateOnly tot)
    {
        var feestdagen = (await FeestdagGeneratie.InPeriodeAsync(contextFactory, van, tot))
            .ToDictionary(f => f.Datum, f => f.Naam);
        var werkdagen = new List<DateOnly>();
        var overgeslagen = new List<OvergeslagenDag>();
        for (var datum = van; datum <= tot; datum = datum.AddDays(1))
        {
            if (TePresterenBerekening.IsWeekend(datum))
                overgeslagen.Add(new OvergeslagenDag(datum, Weekend));
            else if (feestdagen.TryGetValue(datum, out var feestdag))
                overgeslagen.Add(new OvergeslagenDag(datum, feestdag));
            else
                werkdagen.Add(datum);
        }
        return (werkdagen, overgeslagen);
    }

    private static string GeenWerkdag(OvergeslagenDag dag) =>
        $"Op {Tijdsweergave.Weekdag(dag.Datum)} {Tijdsweergave.Datum(dag.Datum)} kan geen afwezigheid ingevoerd worden: " +
        (dag.Reden == Weekend ? "het is weekend." : $"het is een feestdag ({dag.Reden}).");

    /// <summary>De afwezigheden van een jaar, gesorteerd op datum; genereert de feestdagen van het jaar bij het eerste gebruik.</summary>
    public async Task<IReadOnlyList<AfwezigheidItem>> VanJaarAsync(int jaar)
    {
        if (!Kalenderjaar.IsGeldig(jaar))
            return [];
        var van = Kalenderjaar.EersteDag(jaar);
        var tot = Kalenderjaar.LaatsteDag(jaar);
        await FeestdagGeneratie.InPeriodeAsync(contextFactory, van, tot);

        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Afwezigheden
            .Where(a => a.Datum >= van && a.Datum <= tot)
            .OrderBy(a => a.Datum).ThenBy(a => a.Deel)
            .Select(a => new AfwezigheidItem(a.Id, a.Datum, a.Soort, a.Deel))
            .ToListAsync();
    }
}
