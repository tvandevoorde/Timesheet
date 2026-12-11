namespace Timesheet.Core.Feestdagen;

/// <summary>Eén wettelijke feestdag zoals de generator hem voorstelt.</summary>
public readonly record struct WettelijkeFeestdag(DateOnly Datum, string Naam);

/// <summary>De 10 Belgische wettelijke feestdagen van een jaar (plan.md §6).</summary>
public static class BelgischeFeestdagen
{
    public static IReadOnlyList<WettelijkeFeestdag> VoorJaar(int jaar)
    {
        var pasen = Paaszondag(jaar);
        return
        [
            new(new DateOnly(jaar, 1, 1), "Nieuwjaar"),
            new(pasen.AddDays(1), "Paasmaandag"),
            new(new DateOnly(jaar, 5, 1), "Dag van de Arbeid"),
            new(pasen.AddDays(39), "O.L.H. Hemelvaart"),
            new(pasen.AddDays(50), "Pinkstermaandag"),
            new(new DateOnly(jaar, 7, 21), "Nationale feestdag"),
            new(new DateOnly(jaar, 8, 15), "O.L.V. Hemelvaart"),
            new(new DateOnly(jaar, 11, 1), "Allerheiligen"),
            new(new DateOnly(jaar, 11, 11), "Wapenstilstand"),
            new(new DateOnly(jaar, 12, 25), "Kerstmis"),
        ];
    }

    /// <summary>Paaszondag in de gregoriaanse kalender, volgens het algoritme van Meeus/Jones/Butcher.</summary>
    public static DateOnly Paaszondag(int jaar)
    {
        var a = jaar % 19;
        var b = jaar / 100;
        var c = jaar % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var maand = (h + l - 7 * m + 114) / 31;
        var dag = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(jaar, maand, dag);
    }
}
