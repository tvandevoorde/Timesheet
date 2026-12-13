using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;
using Timesheet.Core.Feestdagen;

namespace Timesheet.Core.Diensten;

public record MaandOverzicht(int Maand, IReadOnlyList<DagOverzicht> Dagen, IReadOnlyList<KlantTotaal> Totalen);

/// <summary>De klanten die in het overzicht kunnen voorkomen, voor de weergave (code en kleur).</summary>
public record OverzichtKlant(int Id, string Code, string Kleur);

public record Jaaroverzicht(int Jaar, bool HeeftKlanten, IReadOnlyDictionary<int, OverzichtKlant> Klanten, IReadOnlyList<MaandOverzicht> Maanden);

/// <summary>Het overzicht van één dag (dagtotaal per klant), met de klanten voor de weergave.</summary>
/// <param name="DaghelftGrens">De huidige daghelftgrens, voor wat een halve afwezigheid betekent voor registraties.</param>
public record DagTotaal(DagOverzicht Dag, IReadOnlyDictionary<int, OverzichtKlant> Klanten, TimeOnly DaghelftGrens);

public class JaaroverzichtDienst(IDbContextFactory<TimesheetDbContext> contextFactory, TimeProvider klok, IHuidigeGebruiker huidigeGebruiker)
{
    /// <summary>Het overzicht van een jaar; een ongeldig jaar (zie <see cref="Kalenderjaar.IsGeldig"/>) geeft een leeg overzicht.</summary>
    public async Task<Jaaroverzicht> BerekenAsync(int jaar)
    {
        if (!Kalenderjaar.IsGeldig(jaar))
            return new Jaaroverzicht(jaar, HeeftKlanten: false, new Dictionary<int, OverzichtKlant>(), []);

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
        await using var db = await contextFactory.CreateDbContextAsync();
        return new DagTotaal(dagen.Single(), klanten.ToDictionary(k => k.Id), await InstellingenDienst.DaghelftGrensAsync(db, await huidigeGebruiker.IdAsync()));
    }

    /// <summary>Per dag van de periode de zichtbare klanten van de huidige gebruiker met gepresteerde en te presteren minuten.</summary>
    private async Task<(List<OverzichtKlant> Klanten, List<DagOverzicht> Dagen)> BerekenDagenAsync(DateOnly van, DateOnly tot)
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();
        var feestdagen = (await FeestdagGeneratie.InPeriodeAsync(contextFactory, gebruikerId, van, tot))
            .ToDictionary(f => f.Datum, f => f.Naam);

        await using var db = await contextFactory.CreateDbContextAsync();

        var klanten = await db.Klanten
            .Where(k => k.GebruikerId == gebruikerId)
            .OrderBy(k => k.Code)
            .Select(k => new OverzichtKlant(k.Id, k.Code, k.Kleur))
            .ToListAsync();

        var regelingen = (await db.Weekregelingen
                .Where(w => w.Klant.GebruikerId == gebruikerId && w.GeldigVanaf <= tot)
                .Select(w => new { w.KlantId, w.GeldigVanaf, w.WeekMinuten, w.Werkdagen })
                .ToListAsync())
            .ToLookup(w => w.KlantId, w => new WeekregelingPeriode(w.GeldigVanaf, w.WeekMinuten, w.Werkdagen));

        var gepresteerdeMinuten = (await db.Registraties
                .Where(r => r.Project.Klant.GebruikerId == gebruikerId && r.Datum >= van && r.Datum <= tot)
                .Select(r => new { r.Project.KlantId, r.Datum, r.Start, r.Stop })
                .ToListAsync())
            .GroupBy(r => (r.KlantId, r.Datum))
            .ToDictionary(g => g.Key, g => TePresterenBerekening.GepresteerdeMinuten(g.Select(r => (r.Start, r.Stop))));

        var afwezigheden = (await db.Afwezigheden
                .Where(a => a.GebruikerId == gebruikerId && a.Datum >= van && a.Datum <= tot)
                .Select(a => new { a.Datum, a.Soort, a.Deel, a.KlantId })
                .ToListAsync())
            .ToLookup(a => a.Datum, a => new DagAfwezigheid(a.Soort, a.Deel, a.KlantId));

        var vandaag = klok.Vandaag();
        var dagen = new List<DagOverzicht>();
        foreach (var datum in Kalenderdag.Reeks(van, tot))
        {
            var feestdagNaam = feestdagen.GetValueOrDefault(datum);
            var dagAfwezigheden = afwezigheden[datum].OrderBy(a => a.Deel).ToList();
            var klantDagen = klanten
                .Select(k => TePresterenBerekening.KlantDag(
                    k.Id,
                    TePresterenBerekening.Basis(regelingen[k.Id], datum, isFeestdag: feestdagNaam is not null),
                    gepresteerdeMinuten.GetValueOrDefault((k.Id, datum)),
                    dagAfwezigheden))
                .Where(r => TePresterenBerekening.IsZichtbaar(r.GepresteerdeMinuten, r.TePresterenMinuten))
                .ToList();
            dagen.Add(new DagOverzicht(datum, TePresterenBerekening.IsWeekend(datum), datum == vandaag, feestdagNaam, dagAfwezigheden, klantDagen));
        }

        return (klanten, dagen);
    }
}
