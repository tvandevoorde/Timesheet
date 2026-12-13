using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Berekening;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

/// <summary>Wat er op bepaalde dagen al staat, als tekst voor fout- en waarschuwingsmeldingen.</summary>
internal static class DagInhoud
{
    /// <summary>
    /// Per dag de registraties, gesorteerd op start, als "AC 09:00–10:30 Overleg";
    /// met <paramref name="registratieFilter"/> enkel de registraties waarvan (datum, start, stop) daaraan voldoet;
    /// met <paramref name="gebruikerId"/> enkel de registraties van die gebruiker (via de klant van het project).
    /// Zonder <paramref name="gebruikerId"/> komen de registraties van alle gebruikers mee; dat blijft alleen tot ticket 09 zo.
    /// </summary>
    public static async Task<Dictionary<DateOnly, List<string>>> RegistratiesAsync(
        TimesheetDbContext db, IReadOnlyCollection<DateOnly> dagen, Func<DateOnly, TimeOnly, TimeOnly, bool>? registratieFilter = null,
        int? gebruikerId = null)
    {
        var registraties = await db.Registraties
            .Where(r => dagen.Contains(r.Datum) && (gebruikerId == null || r.Project.Klant.GebruikerId == gebruikerId))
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
    /// Per dag de afwezigheden (hele dag, of voormiddag vóór namiddag), eventueel zonder de afwezigheid met id <paramref name="behalveId"/>.
    /// </summary>
    public static async Task<Dictionary<DateOnly, List<DagAfwezigheid>>> AfwezighedenAsync(
        TimesheetDbContext db, IReadOnlyCollection<DateOnly> dagen, int? behalveId = null)
    {
        var afwezigheden = await db.Afwezigheden
            .Where(a => dagen.Contains(a.Datum) && a.Id != behalveId)
            .Select(a => new { a.Datum, a.Soort, a.Deel })
            .ToListAsync();
        return afwezigheden
            .GroupBy(a => a.Datum)
            .ToDictionary(g => g.Key, g => g.OrderBy(a => a.Deel).Select(a => new DagAfwezigheid(a.Soort, a.Deel)).ToList());
    }
}
