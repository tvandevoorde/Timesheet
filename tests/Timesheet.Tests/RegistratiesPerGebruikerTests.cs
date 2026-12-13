using Timesheet.Core.Diensten;
using Timesheet.Core.Domein;

namespace Timesheet.Tests;

/// <summary>Registraties zijn per <b>Gebruiker</b> gescheiden, via de klant van het project.</summary>
public sealed class RegistratiesPerGebruikerTests : IDisposable
{
    private static readonly DateOnly Dinsdag = new(2026, 2, 3);

    private readonly TestDatabank _db = new();
    private readonly VasteGebruiker _b;
    private readonly KlantDienst _klantenA;
    private readonly KlantDienst _klantenB;
    private readonly RegistratieDienst _registratiesA;
    private readonly RegistratieDienst _registratiesB;
    private readonly AfwezigheidDienst _afwezighedenA;
    private readonly JaaroverzichtDienst _overzichtB;

    public RegistratiesPerGebruikerTests()
    {
        var klok = VasteKlok.Op(2026, 2, 10);
        var a = VasteGebruiker.In(_db, "a@voorbeeld.be");
        var b = _b = VasteGebruiker.In(_db, "b@voorbeeld.be");
        _klantenA = new KlantDienst(_db, klok, a);
        _klantenB = new KlantDienst(_db, klok, b);
        _registratiesA = new RegistratieDienst(_db, a);
        _registratiesB = new RegistratieDienst(_db, b);
        _afwezighedenA = new AfwezigheidDienst(_db, a);
        _overzichtB = new JaaroverzichtDienst(_db, klok, b);
    }

    public void Dispose() => _db.Dispose();

    private static async Task<(int Klant, int Project)> KlantMetProjectAsync(KlantDienst dienst, string naam = "Acme", string code = "AC")
    {
        var klant = (await dienst.AanmakenAsync(new KlantInvoer(naam, code, "#1f77b4"))).Waarde;
        await dienst.WeekregelingToevoegenAsync(klant, new DateOnly(2026, 1, 1), 40m);
        var project = (await dienst.ProjectToevoegenAsync(klant, "Algemeen")).Waarde;
        return (klant, project);
    }

    private static RegistratieInvoer Invoer((int Klant, int Project) kp, string start, string stop, string omschrijving = "Werk") =>
        new(kp.Klant, kp.Project, Dinsdag, TimeOnly.Parse(start), TimeOnly.Parse(stop), omschrijving);

    private static async Task<int> GeslaagdAsync(Task<Resultaat<int>> actie)
    {
        var resultaat = await actie;
        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        return resultaat.Waarde;
    }

    [Fact]
    public async Task B_mag_registreren_op_hetzelfde_moment_als_A()
    {
        var acme = await KlantMetProjectAsync(_klantenA);
        var beta = await KlantMetProjectAsync(_klantenB, "Beta", "BE");
        await GeslaagdAsync(_registratiesA.ToevoegenAsync(Invoer(acme, "10:00", "12:00")));

        await GeslaagdAsync(_registratiesB.ToevoegenAsync(Invoer(beta, "10:00", "12:00")));
    }

    [Fact]
    public async Task Het_verlof_van_A_blokkeert_de_registratie_van_B_niet()
    {
        var beta = await KlantMetProjectAsync(_klantenB, "Beta", "BE");
        var verlof = await _afwezighedenA.ToevoegenAsync(new AfwezigheidInvoer(AfwezigheidSoort.Verlof, Dinsdag, Dinsdag));
        Assert.True(verlof.Geslaagd, string.Join("; ", verlof.Fouten));

        await GeslaagdAsync(_registratiesB.ToevoegenAsync(Invoer(beta, "10:00", "12:00")));
    }

    [Fact]
    public async Task B_kan_niet_registreren_op_een_project_van_A()
    {
        var acme = await KlantMetProjectAsync(_klantenA);

        var resultaat = await _registratiesB.ToevoegenAsync(Invoer(acme, "10:00", "12:00"));

        Assert.False(resultaat.Geslaagd);
        Assert.Equal(["Dit project bestaat niet (meer)."], resultaat.Fouten);
        Assert.Empty(await _registratiesA.VanDagAsync(Dinsdag));
    }

    [Fact]
    public async Task B_ziet_de_registraties_van_A_niet()
    {
        var acme = await KlantMetProjectAsync(_klantenA);
        var beta = await KlantMetProjectAsync(_klantenB, "Beta", "BE");
        await GeslaagdAsync(_registratiesA.ToevoegenAsync(Invoer(acme, "09:00", "10:00", "Van A")));
        await GeslaagdAsync(_registratiesB.ToevoegenAsync(Invoer(beta, "13:00", "14:00", "Van B")));

        Assert.Equal(["Van B"], (await _registratiesB.VanDagAsync(Dinsdag)).Select(r => r.Omschrijving));
        Assert.Equal(["Van A"], (await _registratiesA.VanDagAsync(Dinsdag)).Select(r => r.Omschrijving));
    }

    [Fact]
    public async Task Het_dagtotaal_van_B_bevat_de_uren_van_A_niet()
    {
        var acmeA = await KlantMetProjectAsync(_klantenA, "Acme", "AC");
        var acmeB = await KlantMetProjectAsync(_klantenB, "Acme", "AC");
        await GeslaagdAsync(_registratiesA.ToevoegenAsync(Invoer(acmeA, "09:00", "12:00")));
        await GeslaagdAsync(_registratiesB.ToevoegenAsync(Invoer(acmeB, "10:00", "11:00")));

        var dagB = await _overzichtB.DagTotaalAsync(Dinsdag);

        var klant = Assert.Single(dagB.Dag.Klanten);
        Assert.Equal((acmeB.Klant, 60, 480), (klant.KlantId, klant.GepresteerdeMinuten, klant.TePresterenMinuten));
        Assert.Equal([acmeB.Klant], dagB.Klanten.Keys);
    }

    [Fact]
    public async Task De_waarschuwing_bij_een_nieuwe_feestdag_van_B_noemt_alleen_zijn_eigen_registraties()
    {
        var acme = await KlantMetProjectAsync(_klantenA, "Acme", "AC");
        var beta = await KlantMetProjectAsync(_klantenB, "Beta", "BE");
        await GeslaagdAsync(_registratiesA.ToevoegenAsync(Invoer(acme, "09:00", "10:00", "Van A")));
        await GeslaagdAsync(_registratiesB.ToevoegenAsync(Invoer(beta, "13:00", "14:00", "Van B")));

        var resultaat = await new FeestdagDienst(_db, _b).ToevoegenAsync(Dinsdag, "Brugdag");

        Assert.True(resultaat.Geslaagd, string.Join("; ", resultaat.Fouten));
        var waarschuwing = Assert.Single(resultaat.Waarschuwingen);
        Assert.Contains(": BE 13:00–14:00 Van B. ", waarschuwing);
        Assert.DoesNotContain("Van A", waarschuwing);
    }

    /// <summary>B krijgt bij A's id dezelfde fout als bij een onbestaand id.</summary>
    private static async Task AlsOnbestaandAsync(Func<int, Task<Resultaat>> actie, int idVanA)
    {
        var onbestaand = await actie(999);
        var vanA = await actie(idVanA);

        Assert.False(vanA.Geslaagd);
        Assert.Equal(onbestaand.Fouten, vanA.Fouten);
    }

    [Fact]
    public async Task B_kan_de_registratie_van_A_niet_aanpassen_of_verwijderen()
    {
        var acme = await KlantMetProjectAsync(_klantenA);
        var beta = await KlantMetProjectAsync(_klantenB, "Beta", "BE");
        var vanA = await GeslaagdAsync(_registratiesA.ToevoegenAsync(Invoer(acme, "09:00", "10:00", "Van A")));

        await AlsOnbestaandAsync(id => _registratiesB.AanpassenAsync(id, Invoer(beta, "14:00", "15:00", "Gekaapt")), vanA);
        await AlsOnbestaandAsync(_registratiesB.VerwijderenAsync, vanA);

        var registratie = Assert.Single(await _registratiesA.VanDagAsync(Dinsdag));
        Assert.Equal((vanA, acme.Project, new TimeOnly(9, 0), "Van A"),
            (registratie.Id, registratie.ProjectId, registratie.Start, registratie.Omschrijving));
    }
}
