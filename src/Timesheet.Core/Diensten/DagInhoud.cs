using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Weergave;

namespace Timesheet.Core.Diensten;

/// <summary>Wat er op bepaalde dagen al staat, als tekst voor fout- en waarschuwingsmeldingen.</summary>
internal static class DagInhoud
{
    /// <summary>Per dag de registraties, gesorteerd op start, als "AC 09:00–10:30 Overleg".</summary>
    public static async Task<Dictionary<DateOnly, List<string>>> RegistratiesAsync(TimesheetDbContext db, IReadOnlyCollection<DateOnly> dagen)
    {
        var registraties = await db.Registraties
            .Where(r => dagen.Contains(r.Datum))
            .Select(r => new { r.Datum, r.Start, r.Stop, r.Omschrijving, KlantCode = r.Project.Klant.Code })
            .ToListAsync();
        return registraties
            .GroupBy(r => r.Datum)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(r => r.Start)
                    .Select(r => $"{r.KlantCode} {Tijdsweergave.Tijd(r.Start)}–{Tijdsweergave.Tijd(r.Stop)} {r.Omschrijving}")
                    .ToList());
    }

    /// <summary>Per dag het soort afwezigheid, eventueel zonder de afwezigheid met id <paramref name="behalveId"/>.</summary>
    public static async Task<Dictionary<DateOnly, AfwezigheidSoort>> AfwezighedenAsync(
        TimesheetDbContext db, IReadOnlyCollection<DateOnly> dagen, int? behalveId = null)
    {
        var afwezigheden = await db.Afwezigheden
            .Where(a => dagen.Contains(a.Datum) && a.Id != behalveId)
            .Select(a => new { a.Datum, a.Soort })
            .ToListAsync();
        return afwezigheden
            .GroupBy(a => a.Datum)
            .ToDictionary(g => g.Key, g => g.First().Soort);
    }

    /// <summary>Een dag als "dinsdag 03/02/2026".</summary>
    public static string Dag(DateOnly datum) => $"{Tijdsweergave.Weekdag(datum)} {Tijdsweergave.Datum(datum)}";
}
