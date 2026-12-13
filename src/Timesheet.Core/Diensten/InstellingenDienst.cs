using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;

namespace Timesheet.Core.Diensten;

/// <summary>De instellingen van de huidige gebruiker: één rij per gebruiker, met standaard 12:00 aangemaakt bij het eerste gebruik.</summary>
public class InstellingenDienst(IDbContextFactory<TimesheetDbContext> contextFactory, IHuidigeGebruiker huidigeGebruiker)
{
    public async Task<TimeOnly> DaghelftGrensAsync()
    {
        var gebruikerId = await huidigeGebruiker.IdAsync();
        await ZorgVoorRijAsync(gebruikerId);
        await using var db = await contextFactory.CreateDbContextAsync();
        return await DaghelftGrensAsync(db, gebruikerId);
    }

    /// <summary>
    /// De daghelftgrens van een gebruiker binnen een bestaande context, voor de validatie in andere diensten.
    /// Zonder rij (nog nooit gebruikt) geldt de standaardgrens, dezelfde waarde waarmee de rij aangemaakt wordt.
    /// </summary>
    internal static async Task<TimeOnly> DaghelftGrensAsync(TimesheetDbContext db, int gebruikerId) =>
        await db.Instellingen
            .Where(i => i.GebruikerId == gebruikerId)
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

        var gebruikerId = await huidigeGebruiker.IdAsync();
        await ZorgVoorRijAsync(gebruikerId);
        await using var db = await contextFactory.CreateDbContextAsync();
        var instellingen = await db.Instellingen.SingleAsync(i => i.GebruikerId == gebruikerId);
        instellingen.DaghelftGrens = grens.Value;
        await db.SaveChangesAsync();
        return Resultaat.Ok();
    }

    /// <summary>
    /// Maakt de rij van de gebruiker aan met de standaardwaarden als ze nog niet bestaat, in een eigen kortlevende context:
    /// een gelijktijdige aanroep die de rij al aanmaakte, botst op de unieke index en dan geldt die rij.
    /// </summary>
    private async Task ZorgVoorRijAsync(int gebruikerId)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        if (await db.Instellingen.AnyAsync(i => i.GebruikerId == gebruikerId))
            return;

        db.Instellingen.Add(new Instellingen { GebruikerId = gebruikerId, DaghelftGrens = InstellingenRegels.StandaardDaghelftGrens });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Een gelijktijdige aanroep heeft de rij intussen aangemaakt.
        }
    }
}
