using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;

namespace Timesheet.Core.Diensten;

public class InstellingenDienst(IDbContextFactory<TimesheetDbContext> contextFactory, IHuidigeGebruiker huidigeGebruiker)
{
    public async Task<TimeOnly> DaghelftGrensAsync()
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        return await DaghelftGrensAsync(db);
    }

    /// <summary>De daghelftgrens binnen een bestaande context, voor de validatie in andere diensten.</summary>
    internal static async Task<TimeOnly> DaghelftGrensAsync(TimesheetDbContext db) =>
        await db.Instellingen
            .Where(i => i.Id == InstellingenRegels.EnigeId)
            .Select(i => (TimeOnly?)i.DaghelftGrens)
            .SingleOrDefaultAsync() ?? InstellingenRegels.StandaardDaghelftGrens;

    /// <summary>
    /// Past de daghelftgrens aan. Bestaande registraties worden niet opnieuw gecontroleerd (plan.md §5.4):
    /// de nieuwe grens geldt enkel voor nieuwe of aangepaste invoer.
    /// </summary>
    public async Task<Resultaat> DaghelftGrensAanpassenAsync(TimeOnly? grens)
    {
        if (grens is null)
            return Resultaat.Mislukt(["De daghelftgrens is verplicht."]);
        if (!RegistratieRegels.OpTijdStap(grens.Value))
            return Resultaat.Mislukt([$"De daghelftgrens moet op een veelvoud van {RegistratieRegels.TijdStapMinuten} minuten liggen."]);

        await using var db = await contextFactory.CreateDbContextAsync();
        var instellingen = await db.Instellingen.FindAsync(InstellingenRegels.EnigeId);
        if (instellingen is null)
            db.Instellingen.Add(instellingen = new Instellingen { Id = InstellingenRegels.EnigeId, GebruikerId = await huidigeGebruiker.IdAsync() });
        instellingen.DaghelftGrens = grens.Value;
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }
}
