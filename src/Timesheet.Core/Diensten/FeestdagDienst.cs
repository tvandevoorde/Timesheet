using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;
using Timesheet.Core.Feestdagen;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

public record FeestdagItem(int Id, DateOnly Datum, string Naam);

public class FeestdagDienst(IDbContextFactory<TimesheetDbContext> contextFactory, IHuidigeGebruiker huidigeGebruiker)
{
    private const string FeestdagBestaatNiet = "Deze feestdag bestaat niet (meer).";
    private const string FeestdagNietOpgeslagen = "De feestdag kon niet opgeslagen worden: er staat intussen al een feestdag op die datum.";

    /// <summary>De feestdagen van een jaar, gesorteerd op datum; genereert de Belgische feestdagen bij het eerste gebruik van het jaar.</summary>
    public async Task<IReadOnlyList<FeestdagItem>> VanJaarAsync(int jaar)
    {
        if (!Kalenderjaar.IsGeldig(jaar))
            return [];
        var feestdagen = await FeestdagGeneratie.InPeriodeAsync(contextFactory, await huidigeGebruiker.IdAsync(), Kalenderjaar.EersteDag(jaar), Kalenderjaar.LaatsteDag(jaar));
        return feestdagen.Select(f => new FeestdagItem(f.Id, f.Datum, f.Naam)).ToList();
    }

    public async Task<Resultaat<int>> ToevoegenAsync(DateOnly datum, string naam)
    {
        await FeestdagGeneratie.ZorgVoorJaarAsync(contextFactory, await huidigeGebruiker.IdAsync(), datum.Year);
        await using var db = await contextFactory.CreateDbContextAsync();

        (naam, var fouten) = await ValideerAsync(db, await huidigeGebruiker.IdAsync(), datum, naam, bestaandeId: null);
        if (fouten.Count > 0)
            return Resultaat<int>.Mislukt(fouten);

        var feestdag = new Feestdag { Datum = datum, Naam = naam, GebruikerId = await huidigeGebruiker.IdAsync() };
        db.Feestdagen.Add(feestdag);
        if (!await OpslaanAsync(db))
            return Resultaat<int>.Mislukt([FeestdagNietOpgeslagen]);
        return Resultaat<int>.Ok(feestdag.Id, await WaarschuwingenAsync(db, await huidigeGebruiker.IdAsync(), datum));
    }

    /// <summary>
    /// Wat er op de dag van een nieuwe feestdag al staat (plan.md §5.3): registraties en afwezigheden blijven bestaan,
    /// maar de te presteren uren worden 0. Alleen de eigen registraties tellen: de feestdag geldt alleen voor de huidige gebruiker.
    /// </summary>
    private static async Task<List<string>> WaarschuwingenAsync(TimesheetDbContext db, int gebruikerId, DateOnly datum)
    {
        var waarschuwingen = new List<string>();
        if ((await DagInhoud.RegistratiesAsync(db, [datum], gebruikerId)).GetValueOrDefault(datum) is { } registraties)
            waarschuwingen.Add(
                $"Op {Tijdsweergave.Datum(datum)} staan al registraties: {string.Join("; ", registraties)}. " +
                "Die blijven bestaan en tellen mee als gepresteerde uren; er zijn die dag geen te presteren uren meer.");
        if ((await DagInhoud.AfwezighedenAsync(db, [datum], gebruikerId)).TryGetValue(datum, out var afwezigheden))
            waarschuwingen.Add(
                $"Op {Tijdsweergave.Datum(datum)} staat al een afwezigheid ({string.Join("; ", afwezigheden.Select(Afwezigheidsweergave.Naam))}). " +
                "Die blijft bestaan; verwijder ze op het afwezigheidsscherm als ze niet meer nodig is.");
        return waarschuwingen;
    }

    public async Task<Resultaat> AanpassenAsync(int id, DateOnly datum, string naam)
    {
        await FeestdagGeneratie.ZorgVoorJaarAsync(contextFactory, await huidigeGebruiker.IdAsync(), datum.Year);
        await using var db = await contextFactory.CreateDbContextAsync();
        var feestdag = await VanHuidigeGebruikerAsync(db, id);
        if (feestdag is null)
            return Resultaat.Mislukt([FeestdagBestaatNiet]);

        (naam, var fouten) = await ValideerAsync(db, await huidigeGebruiker.IdAsync(), datum, naam, bestaandeId: id);
        if (fouten.Count > 0)
            return Resultaat.Mislukt(fouten);

        var verplaatst = feestdag.Datum != datum;
        feestdag.Datum = datum;
        feestdag.Naam = naam;
        if (!await OpslaanAsync(db))
            return Resultaat.Mislukt([FeestdagNietOpgeslagen]);
        return verplaatst ? Resultaat.Ok(await WaarschuwingenAsync(db, await huidigeGebruiker.IdAsync(), datum)) : Resultaat.Ok();
    }

    public async Task<Resultaat> VerwijderenAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var feestdag = await VanHuidigeGebruikerAsync(db, id);
        if (feestdag is null)
            return Resultaat.Mislukt([FeestdagBestaatNiet]);

        db.Feestdagen.Remove(feestdag);
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }


    /// <summary>De feestdag met dit id, alleen als ze van de huidige gebruiker is: die van een andere gebruiker "bestaat niet".</summary>
    private async Task<Feestdag?> VanHuidigeGebruikerAsync(TimesheetDbContext db, int id)
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();
        return await db.Feestdagen.SingleOrDefaultAsync(f => f.Id == id && f.GebruikerId == gebruikerId);
    }

    /// <summary>Zet de wettelijke Belgische feestdagen van het jaar terug die ontbreken; geeft het aantal toegevoegde terug.</summary>
    public async Task<Resultaat<int>> BelgischeOpnieuwToevoegenAsync(int jaar)
    {
        if (!Kalenderjaar.IsGeldig(jaar))
            return Resultaat<int>.Mislukt([$"{jaar} is geen geldig jaar."]);
        await FeestdagGeneratie.ZorgVoorJaarAsync(contextFactory, await huidigeGebruiker.IdAsync(), jaar);
        await using var db = await contextFactory.CreateDbContextAsync();

        var aantal = await FeestdagGeneratie.OntbrekendeToevoegenAsync(db, await huidigeGebruiker.IdAsync(), jaar);
        if (!await OpslaanAsync(db))
            return Resultaat<int>.Mislukt([FeestdagNietOpgeslagen]);
        return Resultaat<int>.Ok(aantal);
    }

    /// <summary>Kuist de naam op en valideert; geeft de opgekuiste naam terug met de fouten (leeg als alles klopt).</summary>
    private static async Task<(string Naam, List<string> Fouten)> ValideerAsync(TimesheetDbContext db, int gebruikerId, DateOnly datum, string? naam, int? bestaandeId)
    {
        naam = (naam ?? "").Trim();
        var fouten = new List<string>();
        if (naam.Length == 0)
            fouten.Add("De naam van de feestdag is verplicht.");
        else if (naam.Length > FeestdagRegels.MaxNaamLengte)
            fouten.Add($"De naam van de feestdag mag maximaal {FeestdagRegels.MaxNaamLengte} tekens lang zijn.");

        var andere = await db.Feestdagen
            .Where(f => f.GebruikerId == gebruikerId && f.Datum == datum && f.Id != bestaandeId)
            .Select(f => f.Naam)
            .FirstOrDefaultAsync();
        if (andere is not null)
            fouten.Add($"Op {Tijdsweergave.Datum(datum)} staat al een feestdag: {andere}.");
        return (naam, fouten);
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
