using Timesheet.Core.Weergave;

namespace Timesheet.Tests;

/// <summary>Weekuren worden in het klantdetailscherm als tekst ingevoerd, met een Belgische decimale komma.</summary>
public class WeekurenInvoerTests
{
    [Theory]
    [InlineData("37,5", 37.5)]
    [InlineData("37.5", 37.5)]
    [InlineData("40", 40)]
    [InlineData(" 38,25 ", 38.25)]
    [InlineData("0", 0)]
    [InlineData(",5", 0.5)]
    [InlineData("-5", -5)]
    public void Weekuren_met_komma_of_punt_als_decimaalteken_worden_gelezen(string tekst, double verwacht)
    {
        Assert.True(Tijdsweergave.LeesWeekuren(tekst, out var weekuren));
        Assert.Equal((decimal)verwacht, weekuren);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("veertig")]
    [InlineData("1.037,5")]
    [InlineData("37,5,0")]
    [InlineData("37 u")]
    [InlineData("1e2")]
    public void Tekst_die_geen_weekuren_is_wordt_niet_gelezen(string? tekst)
    {
        Assert.False(Tijdsweergave.LeesWeekuren(tekst, out _));
    }

    [Theory]
    [InlineData(2250, "37,5")]
    [InlineData(2400, "40")]
    [InlineData(2265, "37,75")]
    [InlineData(0, "0")]
    public void Weekuren_voor_het_invoerveld_staan_met_een_komma_zonder_eenheid(int weekMinuten, string verwacht)
    {
        Assert.Equal(verwacht, Tijdsweergave.WeekurenVoorInvoer(weekMinuten));
    }
}
