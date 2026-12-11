using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;

namespace Timesheet.Core.Diensten;

/// <summary>Gepresteerde en te presteren minuten van één klant op één dag.</summary>
public record KlantDag(int KlantId, int Gepresteerd, int TePresteren);

/// <summary>Eén dag in het jaaroverzicht, met alleen de klanten die die dag iets te presteren of gepresteerd hebben.</summary>
public record DagOverzicht(DateOnly Datum, bool IsWeekend, bool IsVandaag, IReadOnlyList<KlantDag> Klanten);

/// <summary>Maandtotaal van één klant.</summary>
public record KlantTotaal(int KlantId, int Gepresteerd, int TePresteren);

public record MaandOverzicht(int Maand, IReadOnlyList<DagOverzicht> Dagen, IReadOnlyList<KlantTotaal> Totalen);

/// <summary>De klanten die in het overzicht kunnen voorkomen, voor de weergave (code en kleur).</summary>
public record OverzichtKlant(int Id, string Naam, string Code, string Kleur);

public record Jaaroverzicht(int Jaar, bool HeeftKlanten, IReadOnlyDictionary<int, OverzichtKlant> Klanten, IReadOnlyList<MaandOverzicht> Maanden);

public class JaaroverzichtDienst(IDbContextFactory<TimesheetDbContext> contextFactory, TimeProvider klok)
{
    public async Task<Jaaroverzicht> BerekenAsync(int jaar)
    {
        await using var db = await contextFactory.CreateDbContextAsync();

        var klanten = await db.Klanten
            .OrderBy(k => k.Code)
            .Select(k => new OverzichtKlant(k.Id, k.Naam, k.Code, k.Kleur))
            .ToListAsync();

        var laatsteDag = new DateOnly(jaar, 12, 31);
        var regelingen = (await db.Weekregelingen
                .Where(w => w.GeldigVanaf <= laatsteDag)
                .Select(w => new { w.KlantId, w.GeldigVanaf, w.WeekMinuten })
                .ToListAsync())
            .ToLookup(w => w.KlantId, w => new RegelingPeriode(w.GeldigVanaf, w.WeekMinuten));

        var vandaag = DateOnly.FromDateTime(klok.GetLocalNow().DateTime);
        var maanden = new List<MaandOverzicht>(12);
        for (var maand = 1; maand <= 12; maand++)
        {
            var dagen = new List<DagOverzicht>();
            for (var dag = 1; dag <= DateTime.DaysInMonth(jaar, maand); dag++)
            {
                var datum = new DateOnly(jaar, maand, dag);
                var regels = klanten
                    .Select(k => new KlantDag(k.Id, Gepresteerd: 0, TePresterenBerekening.Basis(regelingen[k.Id], datum)))
                    .Where(r => r.TePresteren > 0 || r.Gepresteerd > 0)
                    .ToList();
                dagen.Add(new DagOverzicht(datum, TePresterenBerekening.IsWeekend(datum), datum == vandaag, regels));
            }

            var totalen = dagen
                .SelectMany(d => d.Klanten)
                .GroupBy(r => r.KlantId)
                .Select(g => new KlantTotaal(g.Key, g.Sum(r => r.Gepresteerd), g.Sum(r => r.TePresteren)))
                .Where(t => t.TePresteren > 0 || t.Gepresteerd > 0)
                .OrderBy(t => klanten.FindIndex(k => k.Id == t.KlantId))
                .ToList();

            maanden.Add(new MaandOverzicht(maand, dagen, totalen));
        }

        return new Jaaroverzicht(jaar, klanten.Count > 0, klanten.ToDictionary(k => k.Id), maanden);
    }
}
