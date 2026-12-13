using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Timesheet.Core.Gebruikers;
using Timesheet.Web.Toegang;

namespace Timesheet.Tests;

/// <summary>De huidige <b>Gebruiker</b> in de app is wie aangemeld is, ook nadat de aanmelding in dezelfde sessie wijzigt.</summary>
public sealed class AangemeldeGebruikerTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly WisselbareAanmelding _aanmelding = new();
    private readonly AangemeldeGebruiker _huidige;
    private readonly GebruikerDienst _gebruikers;

    public AangemeldeGebruikerTests()
    {
        _gebruikers = new GebruikerDienst(_db, VasteKlok.Op(2026, 2, 10));
        _huidige = new AangemeldeGebruiker(_aanmelding, _gebruikers);
    }

    public void Dispose()
    {
        _huidige.Dispose();
        _db.Dispose();
    }

    [Fact]
    public async Task Is_de_gebruiker_van_het_aangemelde_adres()
    {
        _aanmelding.MeldAan("iemand@voorbeeld.be");

        var id = await _huidige.IdAsync();

        Assert.Equal(await _gebruikers.OpzoekenOfAanmakenAsync("iemand@voorbeeld.be"), id);
    }

    [Fact]
    public async Task Na_een_andere_aanmelding_is_het_de_nieuwe_gebruiker()
    {
        _aanmelding.MeldAan("iemand@voorbeeld.be");
        var eerste = await _huidige.IdAsync();

        _aanmelding.MeldAan("collega@voorbeeld.be");
        var tweede = await _huidige.IdAsync();

        Assert.NotEqual(eerste, tweede);
        Assert.Equal(await _gebruikers.OpzoekenOfAanmakenAsync("collega@voorbeeld.be"), tweede);
    }

    [Fact]
    public async Task Na_afmelden_is_er_geen_gebruiker_meer()
    {
        _aanmelding.MeldAan("iemand@voorbeeld.be");
        await _huidige.IdAsync();

        _aanmelding.MeldAf();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await _huidige.IdAsync());
    }

    /// <summary>Aanmelding die in de test wisselt en dat meldt, zoals Blazor doet bij een gewijzigde aanmelding.</summary>
    private sealed class WisselbareAanmelding : AuthenticationStateProvider
    {
        private ClaimsPrincipal _gebruiker = new(new ClaimsIdentity());

        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(_gebruiker));

        public void MeldAan(string email) =>
            Wissel(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, email)], "Test")));

        public void MeldAf() => Wissel(new ClaimsPrincipal(new ClaimsIdentity()));

        private void Wissel(ClaimsPrincipal gebruiker)
        {
            _gebruiker = gebruiker;
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(gebruiker)));
        }
    }
}
