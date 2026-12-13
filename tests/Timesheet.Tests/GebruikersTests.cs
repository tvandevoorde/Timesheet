using Timesheet.Core.Gebruikers;

namespace Timesheet.Tests;

/// <summary>Bij elke aanmelding wordt de <b>Gebruiker</b> met het genormaliseerde e-mailadres opgezocht of aangemaakt.</summary>
public sealed class GebruikersTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly GebruikerDienst _gebruikers;

    public GebruikersTests() => _gebruikers = new GebruikerDienst(_db, VasteKlok.Op(2026, 2, 10));

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Een_volgende_aanmelding_vindt_dezelfde_gebruiker_terug()
    {
        var eerste = await _gebruikers.OpzoekenOfAanmakenAsync("iemand@voorbeeld.be");

        var tweede = await _gebruikers.OpzoekenOfAanmakenAsync("iemand@voorbeeld.be");

        Assert.Equal(eerste, tweede);
    }

    [Fact]
    public async Task Hoofdletters_en_spaties_in_het_adres_maken_geen_andere_gebruiker()
    {
        var eerste = await _gebruikers.OpzoekenOfAanmakenAsync("iemand@voorbeeld.be");

        var tweede = await _gebruikers.OpzoekenOfAanmakenAsync("  Iemand@Voorbeeld.BE ");

        Assert.Equal(eerste, tweede);
    }

    [Fact]
    public async Task Een_ander_adres_is_een_andere_gebruiker()
    {
        var iemand = await _gebruikers.OpzoekenOfAanmakenAsync("iemand@voorbeeld.be");

        var collega = await _gebruikers.OpzoekenOfAanmakenAsync("collega@voorbeeld.be");

        Assert.NotEqual(iemand, collega);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Zonder_adres_is_er_geen_gebruiker(string? email)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _gebruikers.OpzoekenOfAanmakenAsync(email));
    }
}
