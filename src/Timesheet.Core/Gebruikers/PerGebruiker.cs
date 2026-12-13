using Timesheet.Core.Domein;

namespace Timesheet.Core.Gebruikers;

/// <summary>
/// De gegevens van één <b>Gebruiker</b>: elke query in de diensten begint hiermee, zodat niemand de gegevens van een
/// andere gebruiker ziet of wijzigt. Projecten, weekregelingen en registraties horen bij de gebruiker van hun klant.
/// </summary>
internal static class PerGebruiker
{
    public static IQueryable<Klant> VanGebruiker(this IQueryable<Klant> klanten, int gebruikerId) =>
        klanten.Where(k => k.GebruikerId == gebruikerId);

    public static IQueryable<Project> VanGebruiker(this IQueryable<Project> projecten, int gebruikerId) =>
        projecten.Where(p => p.Klant.GebruikerId == gebruikerId);

    public static IQueryable<Weekregeling> VanGebruiker(this IQueryable<Weekregeling> weekregelingen, int gebruikerId) =>
        weekregelingen.Where(w => w.Klant.GebruikerId == gebruikerId);

    public static IQueryable<Registratie> VanGebruiker(this IQueryable<Registratie> registraties, int gebruikerId) =>
        registraties.Where(r => r.Project.Klant.GebruikerId == gebruikerId);

    public static IQueryable<Afwezigheid> VanGebruiker(this IQueryable<Afwezigheid> afwezigheden, int gebruikerId) =>
        afwezigheden.Where(a => a.GebruikerId == gebruikerId);

    public static IQueryable<Feestdag> VanGebruiker(this IQueryable<Feestdag> feestdagen, int gebruikerId) =>
        feestdagen.Where(f => f.GebruikerId == gebruikerId);

    public static IQueryable<FeestdagJaar> VanGebruiker(this IQueryable<FeestdagJaar> jaren, int gebruikerId) =>
        jaren.Where(j => j.GebruikerId == gebruikerId);

    public static IQueryable<Instellingen> VanGebruiker(this IQueryable<Instellingen> instellingen, int gebruikerId) =>
        instellingen.Where(i => i.GebruikerId == gebruikerId);
}
