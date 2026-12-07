using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class ConcentrationTests
{
    private static HoldingLine Priced(decimal value, string? institute = null) =>
        new(new Holding(Guid.NewGuid(), "BTCUSDT", 1m, null, null, null, institute), HoldingStatus.Priced, null, value, null, null);

    [TestMethod]
    public void Check_AHoldingAboveItsLimit_IsWarned()
    {
        var big = Priced(60m);
        var warnings = Concentration.Check([big, Priced(20m), Priced(20m)]);

        var warning = warnings.Single(item => item.Kind == ConcentrationKind.Holding);
        Assert.AreEqual(big.Holding.Id, warning.Holding!.Id);
        Assert.AreEqual(0.6m, warning.Share);
    }

    [TestMethod]
    public void Check_AHoldingAtExactlyItsLimit_IsNotWarned()
    {
        var warnings = Concentration.Check([Priced(25m), Priced(75m)]);

        Assert.IsFalse(warnings.Any(item => item.Kind == ConcentrationKind.Holding && item.Share == 0.25m));
    }

    [TestMethod]
    public void Check_AnInstituteAboveItsLimit_IsWarned()
    {
        var warnings = Concentration.Check([Priced(30m, "UBS"), Priced(30m, "UBS"), Priced(40m, "Swissquote")]);

        var warning = warnings.Single(item => item.Kind == ConcentrationKind.Institute);
        Assert.AreEqual("UBS", warning.Institute);
        Assert.AreEqual(0.6m, warning.Share);
    }

    [TestMethod]
    public void Check_HoldingsWithNoInstitute_AreNeverOneInstitute()
    {
        var warnings = Concentration.Check([Priced(80m), Priced(20m, "UBS")]);

        Assert.IsFalse(warnings.Any(item => item.Kind == ConcentrationKind.Institute));
    }

    [TestMethod]
    public void Check_AnEvenPortfolio_HasNoWarnings()
    {
        var warnings = Concentration.Check([Priced(25m, "A"), Priced(25m, "B"), Priced(25m, "C"), Priced(25m, "D")]);

        Assert.AreEqual(0, warnings.Count);
    }

    [TestMethod]
    public void Check_AnEmptyPortfolio_HasNoWarnings()
    {
        Assert.AreEqual(0, Concentration.Check([]).Count);
    }
}
