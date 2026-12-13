using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

/// <summary>Wat er op bepaalde dagen al staat bij één gebruiker, als tekst voor fout- en waarschuwingsmeldingen.</summary>
internal static class DagInhoud
{
    /// <summary>
    /// Per dag de registraties van de gebruiker (via de klant van het project), gesorteerd op start, als "AC 09:00–10:30 Overleg";
    /// met <paramref name="registratieFilter"/> enkel de registraties waarvan (datum, start, stop) daaraan voldoet.
    /// </summary>
    public static async Task<Dictionary<DateOnly, List<string>>> RegistratiesAsync(
        TimesheetDbContext db, IReadOnlyCollection<DateOnly> dagen, int gebruikerId,
        Func<DateOnly, TimeOnly, TimeOnly, bool>? registratieFilter = null)
    {
        var registraties = await db.Registraties.VanGebruiker(gebruikerId)
            .Where(r => dagen.Contains(r.Datum))
            .Select(r => new { r.Datum, r.Start, r.Stop, r.Omschrijving, KlantCode = r.Project.Klant.Code })
            .ToListAsync();
        return registraties
            .Where(r => registratieFilter is null || registratieFilter(r.Datum, r.Start, r.Stop))
            .GroupBy(r => r.Datum)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(r => r.Start)
                    .Select(r => $"{r.KlantCode} {Tijdsweergave.Tijd(r.Start)}–{Tijdsweergave.Tijd(r.Stop)} {r.Omschrijving}")
                    .ToList());
    }

    /// <summary>
    /// Per dag de afwezigheden van de gebruiker (hele dag, of voormiddag vóór namiddag), eventueel zonder de afwezigheid met id <paramref name="behalveId"/>.
    /// </summary>
    public static async Task<Dictionary<DateOnly, List<DagAfwezigheid>>> AfwezighedenAsync(
        TimesheetDbContext db, IReadOnlyCollection<DateOnly> dagen, int gebruikerId, int? behalveId = null)
    {
        var afwezigheden = await db.Afwezigheden.VanGebruiker(gebruikerId)
            .Where(a => dagen.Contains(a.Datum) && a.Id != behalveId)
            .Select(a => new { a.Datum, a.Soort, a.Deel })
            .ToListAsync();
        return afwezigheden
            .GroupBy(a => a.Datum)
            .ToDictionary(g => g.Key, g => g.OrderBy(a => a.Deel).Select(a => new DagAfwezigheid(a.Soort, a.Deel)).ToList());
    }
}
