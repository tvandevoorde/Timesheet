using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Feestdagen;

namespace Timesheet.Core.Diensten;

public record MaandOverzicht(int Maand, IReadOnlyList<DagOverzicht> Dagen, IReadOnlyList<KlantTotaal> Totalen);

/// <summary>De klanten die in het overzicht kunnen voorkomen, voor de weergave (code en kleur).</summary>
public record OverzichtKlant(int Id, string Code, string Kleur);

public record Jaaroverzicht(int Jaar, bool HeeftKlanten, IReadOnlyDictionary<int, OverzichtKlant> Klanten, IReadOnlyList<MaandOverzicht> Maanden);

/// <summary>Het overzicht van één dag (dagtotaal per klant), met de klanten voor de weergave.</summary>
public record DagTotaal(DagOverzicht Dag, IReadOnlyDictionary<int, OverzichtKlant> Klanten);

public class JaaroverzichtDienst(IDbContextFactory<TimesheetDbContext> contextFactory, TimeProvider klok)
{
    public async Task<Jaaroverzicht> BerekenAsync(int jaar)
    {
        var (klanten, dagen) = await BerekenDagenAsync(Kalenderjaar.EersteDag(jaar), Kalenderjaar.LaatsteDag(jaar));

        var maanden = dagen
            .GroupBy(d => d.Datum.Month)
            .Select(maand => new MaandOverzicht(
                maand.Key,
                maand.ToList(),
                TePresterenBerekening.MaandTotalen(maand)
                    .OrderBy(t => klanten.FindIndex(k => k.Id == t.KlantId))
                    .ToList()))
            .ToList();

        return new Jaaroverzicht(jaar, klanten.Count > 0, klanten.ToDictionary(k => k.Id), maanden);
    }

    public async Task<DagTotaal> DagTotaalAsync(DateOnly datum)
    {
        var (klanten, dagen) = await BerekenDagenAsync(datum, datum);
        return new DagTotaal(dagen.Single(), klanten.ToDictionary(k => k.Id));
    }

    /// <summary>Per dag van de periode de zichtbare klanten met gepresteerde en te presteren minuten.</summary>
    private async Task<(List<OverzichtKlant> Klanten, List<DagOverzicht> Dagen)> BerekenDagenAsync(DateOnly van, DateOnly tot)
    {
        var feestdagen = (await FeestdagGeneratie.InPeriodeAsync(contextFactory, van, tot))
            .ToDictionary(f => f.Datum, f => f.Naam);

        await using var db = await contextFactory.CreateDbContextAsync();

        var klanten = await db.Klanten
            .OrderBy(k => k.Code)
            .Select(k => new OverzichtKlant(k.Id, k.Code, k.Kleur))
            .ToListAsync();

        var regelingen = (await db.Weekregelingen
                .Where(w => w.GeldigVanaf <= tot)
                .Select(w => new { w.KlantId, w.GeldigVanaf, w.WeekMinuten })
                .ToListAsync())
            .ToLookup(w => w.KlantId, w => new WeekregelingPeriode(w.GeldigVanaf, w.WeekMinuten));

        var gepresteerdeMinuten = (await db.Registraties
                .Where(r => r.Datum >= van && r.Datum <= tot)
                .Select(r => new { r.Project.KlantId, r.Datum, r.Start, r.Stop })
                .ToListAsync())
            .GroupBy(r => (r.KlantId, r.Datum))
            .ToDictionary(g => g.Key, g => TePresterenBerekening.GepresteerdeMinuten(g.Select(r => (r.Start, r.Stop))));

        var afwezigheden = (await db.Afwezigheden
                .Where(a => a.Datum >= van && a.Datum <= tot && a.Deel == AfwezigheidDeel.HeleDag)
                .Select(a => new { a.Datum, a.Soort })
                .ToListAsync())
            .ToDictionary(a => a.Datum, a => a.Soort);

        var vandaag = klok.Vandaag();
        var dagen = new List<DagOverzicht>();
        for (var datum = van; datum <= tot; datum = datum.AddDays(1))
        {
            var feestdagNaam = feestdagen.GetValueOrDefault(datum);
            AfwezigheidSoort? afwezigheid = afwezigheden.TryGetValue(datum, out var soort) ? soort : null;
            var klantDagen = klanten
                .Select(k => new KlantDag(
                    k.Id,
                    gepresteerdeMinuten.GetValueOrDefault((k.Id, datum)),
                    TePresterenBerekening.TePresteren(
                        TePresterenBerekening.Basis(regelingen[k.Id], datum, isFeestdag: feestdagNaam is not null),
                        heleDagAfwezig: afwezigheid is not null)))
                .Where(r => TePresterenBerekening.IsZichtbaar(r.GepresteerdeMinuten, r.TePresterenMinuten))
                .ToList();
            dagen.Add(new DagOverzicht(datum, TePresterenBerekening.IsWeekend(datum), datum == vandaag, feestdagNaam, afwezigheid, klantDagen));
        }

        return (klanten, dagen);
    }
}
