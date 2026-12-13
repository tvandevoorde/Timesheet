using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

/// <summary>Afwezigheden zijn per <b>Gebruiker</b> gescheiden: lijst, totalen, bezette dagen en conflicterende registraties.</summary>
public sealed class AfwezighedenPerGebruikerTests : IDisposable
{
    private static readonly DateOnly Maandag = new(2026, 2, 9);
    private static readonly DateOnly Dinsdag = new(2026, 2, 10);
    private static readonly DateOnly Vrijdag = new(2026, 2, 13);
    private static readonly DateOnly VolgendeDinsdag = new(2026, 2, 17);

    private readonly TestDatabank _db = new();
    private readonly AfwezigheidDienst _afwezighedenA;
    private readonly AfwezigheidDienst _afwezighedenB;

    public AfwezighedenPerGebruikerTests()
    {
        var a = VasteGebruiker.In(_db, "a@voorbeeld.be");
        var b = VasteGebruiker.In(_db, "b@voorbeeld.be");
        _afwezighedenA = new AfwezigheidDienst(_db, a);
        _afwezighedenB = new AfwezigheidDienst(_db, b);
    }

    public void Dispose() => _db.Dispose();

    private static AfwezigheidInvoer Invoer(AfwezigheidSoort soort, DateOnly van, DateOnly? tot = null) => new(soort, van, tot ?? van);

    private static async Task GeslaagdAsync(Task<Resultaat<AfwezigheidToevoeging>> toevoeging)
    {
        var resultaat = await toevoeging;
        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
    }

    [Fact]
    public async Task B_ziet_de_afwezigheden_en_totalen_van_A_niet()
    {
        await GeslaagdAsync(_afwezighedenA.ToevoegenAsync(Invoer(AfwezigheidSoort.Verlof, Maandag, Vrijdag)));
        await GeslaagdAsync(_afwezighedenB.ToevoegenAsync(Invoer(AfwezigheidSoort.Ziekte, VolgendeDinsdag)));

        Assert.Equal([(VolgendeDinsdag, AfwezigheidSoort.Ziekte)], (await _afwezighedenB.VanJaarAsync(2026)).Select(a => (a.Datum, a.Soort)));
        Assert.Equal([new AfwezigheidTotaal(AfwezigheidSoort.Ziekte, 1m)], await _afwezighedenB.TotalenAsync(2026));
        Assert.Equal([new AfwezigheidTotaal(AfwezigheidSoort.Verlof, 5m)], await _afwezighedenA.TotalenAsync(2026));
    }
}
