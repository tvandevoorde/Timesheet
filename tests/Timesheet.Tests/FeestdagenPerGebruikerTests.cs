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

    [Fact]
    public async Task Beide_krijgen_de_tien_Belgische_feestdagen_ook_als_A_het_jaar_eerst_gebruikte()
    {
        var vanA = await _feestdagenA.VanJaarAsync(2026);

        var vanB = await _feestdagenB.VanJaarAsync(2026);

        Assert.Equal(10, vanA.Count);
        Assert.Equal(vanA.Select(f => (f.Datum, f.Naam)), vanB.Select(f => (f.Datum, f.Naam)));
        Assert.Empty(vanA.Select(f => f.Id).Intersect(vanB.Select(f => f.Id)));
    }

    [Fact]
    public async Task Opnieuw_toevoegen_bij_A_raakt_B_niet()
    {
        var wapenstilstandB = (await _feestdagenB.VanJaarAsync(2026)).Single(f => f.Datum == Wapenstilstand);
        await _feestdagenB.VerwijderenAsync(wapenstilstandB.Id);
        var wapenstilstandA = (await _feestdagenA.VanJaarAsync(2026)).Single(f => f.Datum == Wapenstilstand);
        await _feestdagenA.VerwijderenAsync(wapenstilstandA.Id);

        var resultaat = await _feestdagenA.BelgischeOpnieuwToevoegenAsync(2026);

        Assert.Equal(1, resultaat.Waarde);
        Assert.Contains(await _feestdagenA.VanJaarAsync(2026), f => f.Datum == Wapenstilstand);
        Assert.DoesNotContain(await _feestdagenB.VanJaarAsync(2026), f => f.Datum == Wapenstilstand);
    }

    [Fact]
    public async Task Een_brugdag_van_A_staat_niet_in_de_lijst_van_B_en_B_mag_dezelfde_dag_toevoegen()
    {
        var brugdag = new DateOnly(2026, 5, 15);
        Assert.True((await _feestdagenA.ToevoegenAsync(brugdag, "Brugdag")).Geslaagd);

        Assert.DoesNotContain(await _feestdagenB.VanJaarAsync(2026), f => f.Datum == brugdag);
        var vanB = await _feestdagenB.ToevoegenAsync(brugdag, "Vrije dag");
        Assert.True(vanB.Geslaagd, string.Join("; ", vanB.Fouten));
    }

    [Fact]
    public async Task B_kan_een_feestdag_van_A_niet_aanpassen_of_verwijderen()
    {
        var wapenstilstandA = (await _feestdagenA.VanJaarAsync(2026)).Single(f => f.Datum == Wapenstilstand);

        var aangepast = await _feestdagenB.AanpassenAsync(wapenstilstandA.Id, Wapenstilstand, "Andere naam");
        var verwijderd = await _feestdagenB.VerwijderenAsync(wapenstilstandA.Id);

        Assert.Equal(["Deze feestdag bestaat niet (meer)."], aangepast.Fouten);
        Assert.Equal(["Deze feestdag bestaat niet (meer)."], verwijderd.Fouten);
        Assert.Contains(await _feestdagenA.VanJaarAsync(2026), f => (f.Datum, f.Naam) == (Wapenstilstand, "Wapenstilstand"));
    }
}
