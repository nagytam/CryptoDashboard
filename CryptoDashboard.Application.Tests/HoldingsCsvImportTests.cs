using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class HoldingsCsvImportTests
{
    private static readonly IReadOnlyDictionary<string, HoldingKind> Known = new Dictionary<string, HoldingKind>(StringComparer.Ordinal)
    {
        ["BTCUSDT"] = HoldingKind.Coin,
        ["NESN.SW"] = HoldingKind.Stock,
    };

    [TestMethod]
    public void ExportThenParse_KeepsTheStoredFields()
    {
        var coin = new Holding(Guid.NewGuid(), "BTCUSDT", 0.5m, new DateOnly(2025, 3, 1), 20000m, "Cold, \"spare\"", "Example Bank", "Savings");
        var fund = new Holding(Guid.NewGuid(), "", 40m, null, 100m, null, Kind: HoldingKind.Fund, Name: "Index, Fund A", ManualPrice: 131.2m, Currency: "EUR");
        var lines = new[]
        {
            new HoldingLine(coin, HoldingStatus.Priced, new HoldingPrice(40000m, null, IsLive: true), 20000m, 10000m, 10000m),
            new HoldingLine(fund, HoldingStatus.NoPrice, null, null, null, null),
        };

        var result = HoldingsCsv.Parse(HoldingsCsv.ToCsv(lines), Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual(2, result.Holdings.Count);
        var parsedCoin = result.Holdings[0];
        Assert.AreEqual("BTCUSDT", parsedCoin.Symbol);
        Assert.AreEqual(0.5m, parsedCoin.Amount);
        Assert.AreEqual(new DateOnly(2025, 3, 1), parsedCoin.PurchaseDate);
        Assert.AreEqual(20000m, parsedCoin.CostPrice);
        Assert.AreEqual("Cold, \"spare\"", parsedCoin.Note);
        Assert.AreEqual("Example Bank", parsedCoin.Institute);
        Assert.AreEqual("Savings", parsedCoin.Account);
        var parsedFund = result.Holdings[1];
        Assert.IsTrue(parsedFund.IsCustom);
        Assert.AreEqual(HoldingKind.Fund, parsedFund.Kind);
        Assert.AreEqual("Index, Fund A", parsedFund.Name);
        Assert.AreEqual(131.2m, parsedFund.ManualPrice);
        Assert.AreEqual("EUR", parsedFund.Currency);
    }

    [TestMethod]
    public void Parse_FindsColumnsByName_InAnyOrder_AndIgnoresUnknownOnes()
    {
        const string csv = "Amount,Extra,Symbol\r\n2,whatever,ETHUSDT\r\n";
        var known = new Dictionary<string, HoldingKind> { ["ETHUSDT"] = HoldingKind.Coin };

        var result = HoldingsCsv.Parse(csv, known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual("ETHUSDT", result.Holdings.Single().Symbol);
        Assert.AreEqual(2m, result.Holdings.Single().Amount);
    }

    [TestMethod]
    public void Parse_ReadsAFileWithAByteOrderMark()
    {
        const string csv = "\uFEFFSymbol,Amount\r\nBTCUSDT,1\r\n";

        var result = HoldingsCsv.Parse(csv, Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual("BTCUSDT", result.Holdings.Single().Symbol);
    }

    [TestMethod]
    public void Parse_RejectsAnUnknownSymbol_AndKeepsTheOtherRows()
    {
        const string csv = "Symbol,Amount\r\nBTCUSDT,1\r\nDOGEUSDT,5\r\n";

        var result = HoldingsCsv.Parse(csv, Known);

        Assert.AreEqual(1, result.Holdings.Count);
        var issue = result.Issues.Single();
        Assert.AreEqual(2, issue.Position);
        Assert.AreEqual(ImportProblem.UnknownSymbol, issue.Problem);
        Assert.AreEqual("DOGEUSDT", issue.Detail);
    }

    [TestMethod]
    public void Parse_WithoutAmountColumn_RefusesTheFile()
    {
        var result = HoldingsCsv.Parse("Symbol,Note\r\nBTCUSDT,x\r\n", Known);

        Assert.AreEqual(0, result.Holdings.Count);
        var issue = result.Issues.Single();
        Assert.AreEqual(ImportProblem.MissingColumn, issue.Problem);
        Assert.AreEqual("Amount", issue.Detail);
    }

    [TestMethod]
    public void Parse_SkipsBlankRows()
    {
        const string csv = "Symbol,Amount\r\n\r\nBTCUSDT,1\r\n,\r\n";

        var result = HoldingsCsv.Parse(csv, Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual(1, result.Holdings.Count);
    }
}
