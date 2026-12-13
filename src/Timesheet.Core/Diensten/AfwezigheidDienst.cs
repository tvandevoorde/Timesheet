using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;
using Timesheet.Core.Feestdagen;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

/// <summary>
/// Invoer van een afwezigheid: één dag (van = tot) of een periode. Een voormiddag of namiddag kan alleen voor één dag;
/// een periode beslaat altijd hele dagen.
/// </summary>
/// <param name="KlantId">Alleen bij een opleiding: de klant voor wie de opleiding als gepresteerd telt (plan.md §4.3).</param>
public record AfwezigheidInvoer(
    AfwezigheidSoort? Soort, DateOnly Van, DateOnly Tot, AfwezigheidDeel Deel = AfwezigheidDeel.HeleDag, int? KlantId = null);

/// <summary>De nieuwe gegevens van één bestaande afwezigheid: altijd één dag.</summary>
/// <param name="KlantId">Alleen bij een opleiding; null haalt de klant weg.</param>
public record AfwezigheidAanpassing(AfwezigheidSoort? Soort, DateOnly Datum, AfwezigheidDeel Deel, int? KlantId = null);

/// <param name="KlantId">De klant van een opleiding met klant, anders null.</param>
/// <param name="KlantCode">De klantcode van die klant, voor de weergave.</param>
public record AfwezigheidItem(int Id, DateOnly Datum, AfwezigheidSoort Soort, AfwezigheidDeel Deel, int? KlantId = null, string? KlantCode = null);

/// <summary>Een dag uit een periode waarop geen afwezigheid aangemaakt is: een weekenddag, of een feestdag met haar naam.</summary>
public record OvergeslagenDag(DateOnly Datum, string? FeestdagNaam)
{
    public bool IsWeekend => FeestdagNaam is null;
}

public record AfwezigheidToevoeging(IReadOnlyList<DateOnly> Aangemaakt, IReadOnlyList<OvergeslagenDag> Overgeslagen);

public record AfwezigheidTotaal(AfwezigheidSoort Soort, decimal Dagen);

public class AfwezigheidDienst(IDbContextFactory<TimesheetDbContext> contextFactory, IHuidigeGebruiker huidigeGebruiker)
{

    private const string SoortVerplicht = "Kies een soort afwezigheid.";
    private const string DeelVerplicht = "Kies een deel van de dag: hele dag, voormiddag of namiddag.";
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
        if (!Enum.IsDefined(invoer.Deel))
            fouten.Add(DeelVerplicht);
        else if (invoer.Deel != AfwezigheidDeel.HeleDag && invoer.Tot != invoer.Van)
            fouten.Add("Een voormiddag of namiddag kan alleen voor één dag (van = tot); een periode beslaat altijd hele dagen.");
        if (fouten.Count > 0)
            return Resultaat<AfwezigheidToevoeging>.Mislukt(fouten);

        await using var db = await contextFactory.CreateDbContextAsync();
        fouten = await KlantFoutenAsync(db, invoer.Soort!.Value, invoer.KlantId, bestaandeKlantId: null);
        if (fouten.Count > 0)
            return Resultaat<AfwezigheidToevoeging>.Mislukt(fouten);

        var (dagen, overgeslagen) = await WerkdagenAsync(invoer.Van, invoer.Tot);
        if (invoer.Van == invoer.Tot && overgeslagen is [var losseDag])
            return Resultaat<AfwezigheidToevoeging>.Mislukt([GeenWerkdag(losseDag)]);
        if (dagen.Count == 0)
            return Resultaat<AfwezigheidToevoeging>.Mislukt(["Deze periode bevat geen werkdagen: weekends en feestdagen worden overgeslagen."]);

        fouten = await ConflictenAsync(db, dagen, invoer.Deel, behalveId: null);
        if (fouten.Count > 0)
            return Resultaat<AfwezigheidToevoeging>.Mislukt(fouten);

        var gebruikerId = await huidigeGebruiker.IdAsync();
        db.Afwezigheden.AddRange(dagen.Select(datum => new Afwezigheid
        {
            Datum = datum, Soort = invoer.Soort!.Value, Deel = invoer.Deel, KlantId = invoer.KlantId, GebruikerId = gebruikerId,
        }));
        if (!await OpslaanAsync(db))
            return Resultaat<AfwezigheidToevoeging>.Mislukt([AfwezigheidNietOpgeslagen]);
        return Resultaat<AfwezigheidToevoeging>.Ok(new AfwezigheidToevoeging(dagen, overgeslagen));
    }

    /// <summary>
    /// Wijzigt soort, datum, deel en klant van één afwezigheid. Een nieuwe datum volgt de regels van een losse dag; blijft de datum gelijk,
    /// dan mag dat ook als er intussen een feestdag op die dag staat (plan.md §5.3: bestaande afwezigheden blijven bestaan).
    /// </summary>
    public async Task<Resultaat> AanpassenAsync(int id, AfwezigheidAanpassing aanpassing)
    {
        List<string> invoerFouten = [];
        if (aanpassing.Soort is null)
            invoerFouten.Add(SoortVerplicht);
        if (!Enum.IsDefined(aanpassing.Deel))
            invoerFouten.Add(DeelVerplicht);
        if (aanpassing.Soort is not { } soort || invoerFouten.Count > 0)
            return Resultaat.Mislukt(invoerFouten);

        await using var db = await contextFactory.CreateDbContextAsync();
        var afwezigheid = await VanHuidigeGebruikerAsync(db, id);
        if (afwezigheid is null)
            return Resultaat.Mislukt([AfwezigheidBestaatNiet]);

        var klantFouten = await KlantFoutenAsync(db, soort, aanpassing.KlantId, bestaandeKlantId: afwezigheid.KlantId);
        if (klantFouten.Count > 0)
            return Resultaat.Mislukt(klantFouten);

        var datum = aanpassing.Datum;
        if (afwezigheid.Datum != datum && (await WerkdagenAsync(datum, datum)).Overgeslagen is [var geenWerkdag])
            return Resultaat.Mislukt([GeenWerkdag(geenWerkdag)]);

        var fouten = await ConflictenAsync(db, [datum], aanpassing.Deel, behalveId: id);
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        afwezigheid.Soort = soort;
        afwezigheid.Datum = datum;
        afwezigheid.Deel = aanpassing.Deel;
        afwezigheid.KlantId = aanpassing.KlantId;
        if (!await OpslaanAsync(db))
            return Resultaat.Mislukt([AfwezigheidNietOpgeslagen]);
        return Resultaat.Ok();
    }

    public async Task<Resultaat> VerwijderenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var afwezigheid = await VanHuidigeGebruikerAsync(db, id);
        if (afwezigheid is null)
            return Resultaat.Mislukt([AfwezigheidBestaatNiet]);

        db.Afwezigheden.Remove(afwezigheid);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>De afwezigheid met dit id, alleen als ze van de huidige gebruiker is: die van een andere gebruiker "bestaat niet".</summary>
    private async Task<Afwezigheid?> VanHuidigeGebruikerAsync(TimesheetDbContext db, int id)
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();
        return await db.Afwezigheden.SingleOrDefaultAsync(a => a.Id == id && a.GebruikerId == gebruikerId);
    }

    /// <summary>
    /// Het aantal afwezige dagen per soort in een jaar (halve dag = 0,5), in de volgorde Ziekte, Verlof, Opleiding.
    /// Een afwezigheid op een dag die later een feestdag werd, telt niet mee: op die dag was er toch niets te presteren (plan.md §5.3).
    /// </summary>
    public async Task<IReadOnlyList<AfwezigheidTotaal>> TotalenAsync(int jaar)
    {
        var afwezigheden = await VanJaarAsync(jaar);
        if (afwezigheden.Count == 0)
            return [];
        var feestdagen = (await FeestdagGeneratie.InPeriodeAsync(contextFactory, await huidigeGebruiker.IdAsync(), Kalenderjaar.EersteDag(jaar), Kalenderjaar.LaatsteDag(jaar)))
            .Select(f => f.Datum)
            .ToHashSet();
        return afwezigheden
            .Where(a => !feestdagen.Contains(a.Datum))
            .GroupBy(a => a.Soort)
            .OrderBy(g => g.Key)
            .Select(g => new AfwezigheidTotaal(g.Key, g.Sum(a => AfwezigheidRegels.Dagen(a.Deel))))
            .ToList();
    }

    /// <summary>
    /// Dagen die al bezet zijn voor de huidige gebruiker (plan.md §5.2): een afwezigheid die botst met <paramref name="deel"/>, of registraties die er
    /// met de nieuwe afwezigheid (samen met een afwezigheid in de andere daghelft) niet meer zouden mogen volgens §5.1.
    /// Alles of niets: één bezette dag weigert de hele invoer.
    /// </summary>
    private async Task<List<string>> ConflictenAsync(
        TimesheetDbContext db, IReadOnlyCollection<DateOnly> dagen, AfwezigheidDeel deel, int? behalveId)
    {
        var fouten = new List<string>();
        var gebruikerId = await huidigeGebruiker.IdAsync();
        var bestaande = await DagInhoud.AfwezighedenAsync(db, dagen, gebruikerId, behalveId);
        var botsend = bestaande
            .Select(a => (Datum: a.Key, Afwezigheden: a.Value.Where(b => AfwezigheidRegels.Botsen(deel, b.Deel)).ToList()))
            .Where(a => a.Afwezigheden.Count > 0)
            .OrderBy(a => a.Datum)
            .ToList();
        if (botsend.Count > 0)
            fouten.Add("Op deze dag(en) staat al een afwezigheid: " + string.Join("; ", botsend.Select(a =>
                $"{Tijdsweergave.DagEnDatum(a.Datum)} ({string.Join("; ", a.Afwezigheden.Select(Afwezigheidsweergave.Naam))})")) + ".");

        var grens = await InstellingenDienst.DaghelftGrensAsync(db, gebruikerId);
        var registraties = await DagInhoud.RegistratiesAsync(db, dagen, gebruikerId, registratieFilter: (datum, start, stop) =>
            !AfwezigheidRegels.RegistratieToegestaan(
                AfwezigheidRegels.AfwezigeDelen(deel, bestaande.GetValueOrDefault(datum)?.Select(a => a.Deel) ?? []), start, stop, grens));
        if (registraties.Count > 0)
            fouten.Add("Op deze dag(en) staan registraties die dan niet meer mogen; verwijder of verplaats die eerst: " + string.Join("; ",
                registraties.OrderBy(r => r.Key).Select(r => $"{Tijdsweergave.DagEnDatum(r.Key)}: {string.Join(", ", r.Value)}")) + ".");
        return fouten;
    }

    /// <summary>
    /// De klant van een afwezigheid (plan.md §5.2): alleen bij een opleiding, en dan een bestaande, niet-gearchiveerde klant.
    /// Een bestaande afwezigheid mag haar klant behouden ook als die intussen gearchiveerd is (zoals een registratie op een gearchiveerd project).
    /// </summary>
    private async Task<List<string>> KlantFoutenAsync(TimesheetDbContext db, AfwezigheidSoort soort, int? klantId, int? bestaandeKlantId)
    {
        if (klantId is not { } id)
            return [];
        if (!AfwezigheidRegels.KlantToegestaan(soort))
            return [$"Een klant kan alleen bij een opleiding aangeduid worden, niet bij {Afwezigheidsweergave.Naam(soort).ToLowerInvariant()}."];

        var gebruikerId = await huidigeGebruiker.IdAsync();
        var klant = await db.Klanten.SingleOrDefaultAsync(k => k.Id == id && k.GebruikerId == gebruikerId);
        if (klant is null)
            return ["Deze klant bestaat niet (meer)."];
        if (!await KiesbareKlanten(db, gebruikerId, bestaandeKlantId).AnyAsync(k => k.Id == id))
            return [$"De klant {klant.Naam} is gearchiveerd en kan niet gekozen worden voor een opleiding."];
        return [];
    }

    /// <summary>
    /// De klanten die een opleiding kan aanduiden, gesorteerd op code: de actieve klanten, en bij het aanpassen ook de
    /// (intussen gearchiveerde) klant van die afwezigheid, zodat ze die kan behouden.
    /// </summary>
    public async Task<IReadOnlyList<KlantKeuze>> KiesbareKlantenAsync(int? afwezigheidId = null)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var gebruikerId = await huidigeGebruiker.IdAsync();
        var huidigeKlantId = afwezigheidId is null
            ? null
            : await db.Afwezigheden
                .Where(a => a.Id == afwezigheidId && a.GebruikerId == gebruikerId)
                .Select(a => a.KlantId)
                .SingleOrDefaultAsync();
        return await KiesbareKlanten(db, gebruikerId, huidigeKlantId)
            .OrderBy(k => k.Code)
            .Select(k => new KlantKeuze(k.Id, k.Code, k.Naam, k.Gearchiveerd))
            .ToListAsync();
    }

    /// <summary>Eén regel voor de keuzelijst en de validatie: een eigen klant, actief of de huidige klant van de afwezigheid.</summary>
    private static IQueryable<Klant> KiesbareKlanten(TimesheetDbContext db, int gebruikerId, int? huidigeKlantId) =>
        db.Klanten.Where(k => k.GebruikerId == gebruikerId && (!k.Gearchiveerd || k.Id == huidigeKlantId));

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
        var feestdagen = (await FeestdagGeneratie.InPeriodeAsync(contextFactory, await huidigeGebruiker.IdAsync(), van, tot))
            .ToDictionary(f => f.Datum, f => f.Naam);
        var werkdagen = new List<DateOnly>();
        var overgeslagen = new List<OvergeslagenDag>();
        foreach (var datum in Kalenderdag.Reeks(van, tot))
        {
            if (TePresterenBerekening.IsWeekend(datum))
                overgeslagen.Add(new OvergeslagenDag(datum, FeestdagNaam: null));
            else if (feestdagen.TryGetValue(datum, out var feestdag))
                overgeslagen.Add(new OvergeslagenDag(datum, feestdag));
            else
                werkdagen.Add(datum);
        }
        return (werkdagen, overgeslagen);
    }

    private static string GeenWerkdag(OvergeslagenDag dag) =>
        $"Op {Tijdsweergave.DagEnDatum(dag.Datum)} kan geen afwezigheid ingevoerd worden: " +
        (dag.IsWeekend ? "het is weekend." : $"het is een feestdag ({dag.FeestdagNaam}).");

    /// <summary>
    /// De eigen afwezigheden van een jaar, gesorteerd op datum; genereert de feestdagen van het jaar bij het eerste gebruik.
    /// </summary>
    public async Task<IReadOnlyList<AfwezigheidItem>> VanJaarAsync(int jaar)
    {
        if (!Kalenderjaar.IsGeldig(jaar))
            return [];
        var van = Kalenderjaar.EersteDag(jaar);
        var tot = Kalenderjaar.LaatsteDag(jaar);
        var gebruikerId = await huidigeGebruiker.IdAsync();
        await FeestdagGeneratie.InPeriodeAsync(contextFactory, gebruikerId, van, tot);

        await using var db = await contextFactory.CreateDbContextAsync();
        return await db.Afwezigheden
            .Where(a => a.GebruikerId == gebruikerId && a.Datum >= van && a.Datum <= tot)
            .OrderBy(a => a.Datum).ThenBy(a => a.Deel)
            .Select(a => new AfwezigheidItem(a.Id, a.Datum, a.Soort, a.Deel, a.KlantId, a.Klant != null ? a.Klant.Code : null))
            .ToListAsync();
    }
}
