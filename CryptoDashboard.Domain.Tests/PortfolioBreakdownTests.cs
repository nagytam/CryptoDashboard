using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PortfolioBreakdownTests
{
    private static HoldingLine Priced(decimal value, string? institute = null, HoldingKind kind = HoldingKind.Coin) =>
        Line(HoldingStatus.Priced, value, institute, kind);

    private static HoldingLine Line(HoldingStatus status, decimal? value, string? institute = null, HoldingKind kind = HoldingKind.Coin)
    {
        var holding = new Holding(Guid.NewGuid(), kind == HoldingKind.Coin ? "BTCUSDT" : "", 1m, null, null, null, institute, Kind: kind,
            Name: kind == HoldingKind.Coin ? null : "Fund", ManualPrice: kind == HoldingKind.Coin ? null : 1m);
        return new HoldingLine(holding, status, null, value, null, null);
    }

    [TestMethod]
    public void ByInstitute_SumsTheValueOfEachInstituteLargestFirst()
    {
        var slices = PortfolioBreakdown.ByInstitute([
            Priced(100m, "UBS"),
            Priced(300m, "Swissquote"),
            Priced(200m, "UBS"),
        ]);

        CollectionAssert.AreEqual(new[] { "UBS", "Swissquote" }, slices.Select(slice => slice.Key).ToArray());
        Assert.AreEqual(300m, slices[0].Value);
        Assert.AreEqual(2, slices[0].Count);
        Assert.AreEqual(0.5m, slices[0].Share);
        Assert.AreEqual(0.5m, slices[1].Share);
    }

    [TestMethod]
    public void ByInstitute_GroupsAHoldingWithNoInstituteAndATrimmedNameTogether()
    {
        var slices = PortfolioBreakdown.ByInstitute([
            Priced(10m),
            Priced(20m, "   "),
            Priced(30m, " Raiffeisen "),
            Priced(40m, "Raiffeisen"),
        ]);

        Assert.AreEqual(2, slices.Count);
        Assert.AreEqual(PortfolioBreakdown.NoInstitute, slices[1].Key);
        Assert.AreEqual(30m, slices[1].Value);
        Assert.AreEqual("Raiffeisen", slices[0].Key);
        Assert.AreEqual(70m, slices[0].Value);
    }

    [TestMethod]
    public void ByKind_GroupsCoinsStocksAndFunds()
    {
        var slices = PortfolioBreakdown.ByKind([
            Priced(50m, kind: HoldingKind.Coin),
            Priced(50m, kind: HoldingKind.Stock),
            Priced(50m, kind: HoldingKind.Fund),
            Priced(50m, kind: HoldingKind.Coin),
        ]);

        Assert.AreEqual(HoldingKind.Coin, slices[0].Key);
        Assert.AreEqual(100m, slices[0].Value);
        Assert.AreEqual(0.5m, slices[0].Share);
        Assert.AreEqual(3, slices.Count);
    }

    [TestMethod]
    public void By_LeavesOutUnpricedHoldingsAndZeroValues()
    {
        var slices = PortfolioBreakdown.ByKind([
            Priced(100m),
            Line(HoldingStatus.NoPrice, null),
            Line(HoldingStatus.NotBoughtYet, null, kind: HoldingKind.Stock),
            Priced(0m, kind: HoldingKind.Fund),
        ]);

        Assert.AreEqual(1, slices.Count);
        Assert.AreEqual(1, slices[0].Count);
        Assert.AreEqual(1m, slices[0].Share);
    }

    [TestMethod]
    public void By_WithNothingToChart_IsEmpty()
    {
        Assert.AreEqual(0, PortfolioBreakdown.ByInstitute([Line(HoldingStatus.NoPrice, null)]).Count);
        Assert.AreEqual(0, PortfolioBreakdown.ByKind([]).Count);
    }
}
