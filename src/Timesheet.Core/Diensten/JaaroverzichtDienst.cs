using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;

namespace Timesheet.Core.Diensten;

public record MaandOverzicht(int Maand, IReadOnlyList<DagOverzicht> Dagen, IReadOnlyList<KlantTotaal> Totalen);

/// <summary>De klanten die in het overzicht kunnen voorkomen, voor de weergave (code en kleur).</summary>
public record OverzichtKlant(int Id, string Code, string Kleur);

public record Jaaroverzicht(int Jaar, bool HeeftKlanten, IReadOnlyDictionary<int, OverzichtKlant> Klanten, IReadOnlyList<MaandOverzicht> Maanden);

public class JaaroverzichtDienst(IDbContextFactory<TimesheetDbContext> contextFactory, TimeProvider klok)
{
    public async Task<Jaaroverzicht> BerekenAsync(int jaar)
    {
        await using var db = await contextFactory.CreateDbContextAsync();

        var klanten = await db.Klanten
            .OrderBy(k => k.Code)
            .Select(k => new OverzichtKlant(k.Id, k.Code, k.Kleur))
            .ToListAsync();

        var laatsteDag = new DateOnly(jaar, 12, 31);
        var regelingen = (await db.Weekregelingen
                .Where(w => w.GeldigVanaf <= laatsteDag)
                .Select(w => new { w.KlantId, w.GeldigVanaf, w.WeekMinuten })
                .ToListAsync())
            .ToLookup(w => w.KlantId, w => new WeekregelingPeriode(w.GeldigVanaf, w.WeekMinuten));

        var vandaag = klok.Vandaag();
        var maanden = new List<MaandOverzicht>(12);
        for (var maand = 1; maand <= 12; maand++)
        {
            var dagen = new List<DagOverzicht>();
            for (var dag = 1; dag <= DateTime.DaysInMonth(jaar, maand); dag++)
            {
                var datum = new DateOnly(jaar, maand, dag);
                var klantDagen = klanten
                    .Select(k => new KlantDag(k.Id, GepresteerdeMinuten: 0, TePresterenBerekening.Basis(regelingen[k.Id], datum)))
                    .Where(r => TePresterenBerekening.IsZichtbaar(r.GepresteerdeMinuten, r.TePresterenMinuten))
                    .ToList();
                dagen.Add(new DagOverzicht(datum, TePresterenBerekening.IsWeekend(datum), datum == vandaag, klantDagen));
            }

            var totalen = TePresterenBerekening.MaandTotalen(dagen)
                .OrderBy(t => klanten.FindIndex(k => k.Id == t.KlantId))
                .ToList();
            maanden.Add(new MaandOverzicht(maand, dagen, totalen));
        }

        return new Jaaroverzicht(jaar, klanten.Count > 0, klanten.ToDictionary(k => k.Id), maanden);
    }
}
