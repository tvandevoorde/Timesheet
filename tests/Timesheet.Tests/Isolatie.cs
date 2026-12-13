using Timesheet.Core.Diensten;

namespace Timesheet.Tests;

/// <summary>Gedeelde controles voor de tests die nagaan dat elke <b>Gebruiker</b> alleen zijn eigen gegevens ziet en wijzigt.</summary>
internal static class Isolatie
{
    /// <summary>
    /// B krijgt bij het id van A dezelfde fout als bij een onbestaand id: een gegeven van een andere gebruiker "bestaat niet".
    /// Of A's gegevens ongewijzigd bleven, controleert de test zelf.
    /// </summary>
    public static async Task AlsOnbestaandAsync(Func<int, Task<Resultaat>> actie, int idVanA)
    {
        var onbestaand = await actie(999);
        var vanA = await actie(idVanA);

        Assert.False(vanA.Geslaagd);
        Assert.Equal(onbestaand.Fouten, vanA.Fouten);
    }
}
