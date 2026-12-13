using Timesheet.Core.Diensten;

namespace Timesheet.Tests;

/// <summary>Elke <b>Gebruiker</b> heeft een eigen lijst <b>Feestdagen</b> (spec, user stories 16–18).</summary>
public sealed class FeestdagenPerGebruikerTests : IDisposable
{
    private static readonly DateOnly Wapenstilstand = new(2026, 11, 11);

    private readonly TestDatabank _db = new();
    private readonly FeestdagDienst _feestdagenA;
    private readonly FeestdagDienst _feestdagenB;

    public FeestdagenPerGebruikerTests()
    {
        _feestdagenA = new FeestdagDienst(_db, VasteGebruiker.In(_db, "a@voorbeeld.be"));
        _feestdagenB = new FeestdagDienst(_db, VasteGebruiker.In(_db, "b@voorbeeld.be"));
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Een_feestdag_die_A_verwijdert_blijft_bij_B()
    {
        await _feestdagenB.VanJaarAsync(2026);
        var wapenstilstandA = (await _feestdagenA.VanJaarAsync(2026)).Single(f => f.Datum == Wapenstilstand);

        var resultaat = await _feestdagenA.VerwijderenAsync(wapenstilstandA.Id);

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.DoesNotContain(await _feestdagenA.VanJaarAsync(2026), f => f.Datum == Wapenstilstand);
        Assert.Contains(await _feestdagenB.VanJaarAsync(2026), f => f.Datum == Wapenstilstand);
    }
}
