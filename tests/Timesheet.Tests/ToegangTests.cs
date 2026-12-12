using Timesheet.Core.Toegang;

namespace Timesheet.Tests;

/// <summary>Alleen toegelaten e-mailadressen komen binnen; een onveilige configuratie start de app niet.</summary>
public class ToegangTests
{
    private static readonly string[] Toegelaten = ["eigenaar@voorbeeld.be"];

    [Theory]
    [InlineData("eigenaar@voorbeeld.be")]
    [InlineData("Eigenaar@Voorbeeld.BE")]
    [InlineData("  eigenaar@voorbeeld.be ")]
    public void Een_toegelaten_e_mailadres_komt_binnen_ongeacht_hoofdletters_en_spaties(string email)
    {
        Assert.True(ToegangsRegels.IsToegelaten(email, Toegelaten));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("iemand@voorbeeld.be")]
    [InlineData("eigenaar@voorbeeld.be.aanvaller.com")]
    public void Een_ander_of_ontbrekend_e_mailadres_komt_niet_binnen(string? email)
    {
        Assert.False(ToegangsRegels.IsToegelaten(email, Toegelaten));
    }

    [Fact]
    public void Zonder_toegelaten_adressen_komt_niemand_binnen()
    {
        Assert.False(ToegangsRegels.IsToegelaten("eigenaar@voorbeeld.be", []));
    }

    private static ToegangsConfiguratie Productie(bool testLogin = false, string? clientId = "id", string? clientSecret = "geheim", string[]? toegelaten = null) =>
        new(IsDevelopment: false, testLogin, clientId, clientSecret, toegelaten ?? Toegelaten);

    [Fact]
    public void Een_volledige_productieconfiguratie_is_geldig()
    {
        Assert.Empty(ToegangsRegels.Valideer(Productie()));
    }

    [Fact]
    public void De_test_login_is_in_productie_verboden()
    {
        Assert.Contains(ToegangsRegels.Valideer(Productie(testLogin: true)), f => f.Contains("test-login", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(null, "geheim")]
    [InlineData("id", null)]
    [InlineData(" ", "geheim")]
    public void Productie_zonder_volledige_Google_gegevens_is_ongeldig(string? clientId, string? clientSecret)
    {
        Assert.Contains(ToegangsRegels.Valideer(Productie(clientId: clientId, clientSecret: clientSecret)), f => f.Contains("Google"));
    }

    [Fact]
    public void Zonder_toegelaten_e_mailadressen_is_de_configuratie_ongeldig()
    {
        Assert.Contains(ToegangsRegels.Valideer(Productie(toegelaten: [" "])), f => f.Contains("e-mailadres"));
    }

    [Fact]
    public void In_development_volstaat_de_test_login()
    {
        Assert.Empty(ToegangsRegels.Valideer(new ToegangsConfiguratie(IsDevelopment: true, TestLogin: true, null, null, Toegelaten)));
    }

    [Fact]
    public void In_development_zonder_Google_en_zonder_test_login_kan_niemand_aanmelden()
    {
        Assert.NotEmpty(ToegangsRegels.Valideer(new ToegangsConfiguratie(IsDevelopment: true, TestLogin: false, null, null, Toegelaten)));
    }
}
