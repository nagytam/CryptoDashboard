using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class HoldingsQifTests
{
    private static readonly IReadOnlyDictionary<string, HoldingKind> Known = new Dictionary<string, HoldingKind>(StringComparer.Ordinal)
    {
        ["BTCUSDT"] = HoldingKind.Coin,
        ["NESN.SW"] = HoldingKind.Stock,
    };

    private static HoldingLine Line(Holding holding) =>
        new(holding, HoldingStatus.Priced, new HoldingPrice(40000m, null, IsLive: true), null, null, null);

    [TestMethod]
    public void ExportThenImport_KeepsEachBuyLot()
    {
        var lines = new[]
        {
            Line(new Holding(Guid.NewGuid(), "BTCUSDT", 0.25m, new DateOnly(2024, 1, 15), 42000.5m, "Cold storage")),
            Line(new Holding(Guid.NewGuid(), "BTCUSDT", 1m, null, null, null)),
        };

        var result = HoldingsQif.Import(HoldingsQif.Export(lines), Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual(2, result.Holdings.Count);
        var first = result.Holdings[0];
        Assert.AreEqual(0.25m, first.Amount);
        Assert.AreEqual(new DateOnly(2024, 1, 15), first.PurchaseDate);
        Assert.AreEqual(42000.5m, first.CostPrice);
        Assert.AreEqual("Cold storage", first.Note);
        Assert.IsNull(result.Holdings[1].PurchaseDate);
        Assert.IsNull(result.Holdings[1].CostPrice);
    }

    [TestMethod]
    public void Export_OmitsTheCostOfAHoldingNotInDollars()
    {
        var stock = new Holding(Guid.NewGuid(), "NESN.SW", 10m, new DateOnly(2024, 2, 1), 90m, null, Currency: "CHF");

        var text = HoldingsQif.Export([Line(stock)]);

        Assert.IsFalse(text.Contains("\r\nI90", StringComparison.Ordinal));
        Assert.IsFalse(text.Contains("\r\nT900", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Import_ReadsTheDateFormatsOfQuickenAndOthers()
    {
        const string qif = "!Type:Invst\r\nD12/24'26\r\nNBuy\r\nYBTCUSDT\r\nQ1\r\n^\r\n" +
            "D12/24/26\r\nNBuy\r\nYBTCUSDT\r\nQ2\r\n^\r\n" +
            "D2026-12-24\r\nNBuy\r\nYBTCUSDT\r\nQ3\r\n^\r\n";

        var result = HoldingsQif.Import(qif, Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual(3, result.Holdings.Count);
        Assert.IsTrue(result.Holdings.All(holding => holding.PurchaseDate == new DateOnly(2026, 12, 24)));
    }

    [TestMethod]
    public void Import_ReportsSalesAndKeepsTheBuys()
    {
        const string qif = "!Type:Invst\r\nNSell\r\nYBTCUSDT\r\nQ1\r\n^\r\nNBuy\r\nYBTCUSDT\r\nQ2\r\n^\r\n";

        var result = HoldingsQif.Import(qif, Known);

        Assert.AreEqual(1, result.Holdings.Count);
        var issue = result.Issues.Single();
        Assert.AreEqual(ImportProblem.UnsupportedAction, issue.Problem);
        Assert.AreEqual("Sell", issue.Detail);
        Assert.AreEqual(1, issue.Position);
    }

    [TestMethod]
    public void Import_SkipsOtherAccountTypesWithOneReport()
    {
        const string qif = "!Type:Bank\r\nDStatement\r\nT5\r\n^\r\nD12/24/26\r\nNBuy\r\nYBTCUSDT\r\nQ1\r\n^\r\n";

        var result = HoldingsQif.Import(qif, Known);

        Assert.AreEqual(0, result.Holdings.Count);
        var issue = result.Issues.Single();
        Assert.AreEqual(ImportProblem.UnsupportedType, issue.Problem);
        Assert.AreEqual("Bank", issue.Detail);
    }

    [TestMethod]
    public void Import_RefusesAFileWithNoTypeLine()
    {
        var result = HoldingsQif.Import("NBuy\r\nYBTCUSDT\r\nQ1\r\n^\r\n", Known);

        Assert.AreEqual(0, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.NotThisFormat, result.Issues.Single().Problem);
    }
}
