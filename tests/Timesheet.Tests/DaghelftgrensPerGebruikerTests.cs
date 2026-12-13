using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

/// <summary>Elke <b>Gebruiker</b> heeft een eigen <b>Daghelftgrens</b>, standaard 12:00 (spec, user story 19).</summary>
public sealed class DaghelftgrensPerGebruikerTests : IDisposable
{
    private readonly TestDatabank _db = new();
    private readonly VasteGebruiker _a;
    private readonly VasteGebruiker _b;

    public DaghelftgrensPerGebruikerTests()
    {
        _a = VasteGebruiker.In(_db, "a@voorbeeld.be");
        _b = VasteGebruiker.In(_db, "b@voorbeeld.be");
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task De_daghelftgrens_13_00_van_A_verandert_de_12_00_van_B_niet()
    {
        Assert.Equal(new TimeOnly(12, 0), await new InstellingenDienst(_db, _b).DaghelftGrensAsync());

        var resultaat = await new InstellingenDienst(_db, _a).DaghelftGrensAanpassenAsync(new TimeOnly(13, 0));

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        Assert.Equal(new TimeOnly(13, 0), await new InstellingenDienst(_db, _a).DaghelftGrensAsync());
        Assert.Equal(new TimeOnly(12, 0), await new InstellingenDienst(_db, _b).DaghelftGrensAsync());
    }

    [Fact]
    public async Task De_controle_van_registraties_en_afwezigheden_van_B_gebruikt_de_grens_van_B()
    {
        var dinsdag = new DateOnly(2026, 2, 3);
        var klok = VasteKlok.Op(2026, 2, 10);
        await new InstellingenDienst(_db, _a).DaghelftGrensAanpassenAsync(new TimeOnly(13, 0));
        var klanten = new KlantDienst(_db, klok, _b);
        var klant = (await klanten.AanmakenAsync(new KlantInvoer("Acme", "AC", "#1f77b4"))).Waarde;
        var project = (await klanten.ProjectToevoegenAsync(klant, "Algemeen")).Waarde;
        var registraties = new RegistratieDienst(_db, _b);
        var afwezigheden = new AfwezigheidDienst(_db, _b);

        var registratie = await registraties.ToevoegenAsync(
            new RegistratieInvoer(klant, project, dinsdag, new TimeOnly(12, 0), new TimeOnly(13, 0), "Werk"));
        var verlof = await afwezigheden.ToevoegenAsync(
            new AfwezigheidInvoer(AfwezigheidSoort.Verlof, dinsdag, dinsdag, AfwezigheidDeel.Voormiddag));

        Assert.True(registratie.Geslaagd, string.Join("; ", registratie.Fouten));
        Assert.True(verlof.Geslaagd, string.Join("; ", verlof.Fouten));
        Assert.Equal(new TimeOnly(12, 0), (await new JaaroverzichtDienst(_db, klok, _b).DagTotaalAsync(dinsdag)).DaghelftGrens);
    }
}
