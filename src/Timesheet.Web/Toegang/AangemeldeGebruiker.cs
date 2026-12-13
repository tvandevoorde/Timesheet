using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Timesheet.Core.Gebruikers;

namespace Timesheet.Web.Toegang;

/// <summary>De huidige gebruiker is wie aangemeld is: het e-mailadres uit de aanmelding, opgezocht als <b>Gebruiker</b>.</summary>
internal sealed class AangemeldeGebruiker : IHuidigeGebruiker, IDisposable
{
    private readonly AuthenticationStateProvider _authenticatie;
    private readonly GebruikerDienst _gebruikers;
    private int? _id;

    public AangemeldeGebruiker(AuthenticationStateProvider authenticatie, GebruikerDienst gebruikers)
    {
        _authenticatie = authenticatie;
        _gebruikers = gebruikers;
        _authenticatie.AuthenticationStateChanged += VergeetGebruiker;
    }

    public async ValueTask<int> IdAsync()
    {
        if (_id is { } id)
            return id;
        var status = await _authenticatie.GetAuthenticationStateAsync();
        var email = status.User.FindFirstValue(ClaimTypes.Email)
            ?? throw new InvalidOperationException("Er is niemand aangemeld: de diensten hebben een gebruiker nodig.");
        // De aanmelding maakte de gebruiker al aan; opzoeken-of-aanmaken vangt ook een aanmeldcookie van vóór de gebruikers op.
        _id = await _gebruikers.OpzoekenOfAanmakenAsync(email);
        return _id.Value;
    }

    private void VergeetGebruiker(Task<AuthenticationState> _) => _id = null;

    public void Dispose() => _authenticatie.AuthenticationStateChanged -= VergeetGebruiker;
}
