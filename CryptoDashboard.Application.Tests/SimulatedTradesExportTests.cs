using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Simulation;
using CryptoDashboard.Domain.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class SimulatedTradesExportTests
{
    [TestMethod]
    public void ToCsv_WritesOneRowPerTradeWithTheFeeAndEnglishActions()
    {
        var trades = new[]
        {
            new SimulatedTrade(new DateOnly(2024, 1, 2), TradeSide.Buy, 100m, 0.99m, 99m, 99m, 1m),
            new SimulatedTrade(new DateOnly(2024, 1, 9), TradeSide.Sell, 110m, 0.99m, 108.9m, 108.9m, 0.1m),
        };

        var csv = SimulatedTradesExport.ToCsv("BTC", trades);

        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.AreEqual("Date,Coin,Action,Price (USD),Quantity,Amount (USD),Fee (USD),Portfolio after (USD)", lines[0]);
        Assert.AreEqual("2024-01-02,BTC,Buy,100,0.99,99,1,99", lines[1]);
        Assert.AreEqual("2024-01-09,BTC,Sell,110,0.99,108.9,0.1,108.9", lines[2]);
        Assert.AreEqual(3, lines.Length);
    }

    [TestMethod]
    public void ToCsv_QuotesAFieldThatContainsAComma()
    {
        var trade = new SimulatedTrade(new DateOnly(2024, 1, 2), TradeSide.Buy, 1m, 1m, 1m, 1m, 0m);

        var line = SimulatedTradesExport.ToCsv("A,B", [trade]).Split("\r\n")[1];

        Assert.AreEqual("2024-01-02,\"A,B\",Buy,1,1,1,0,1", line);
    }

    [TestMethod]
    public void FileName_UsesTheCoinSymbol()
    {
        Assert.AreEqual("ETH-simulated-trades.csv", SimulatedTradesExport.FileName("ETH"));
    }

    [TestMethod]
    public void DataFreshness_ReportsCandlesOlderThanThreeDays()
    {
        var today = new DateOnly(2026, 11, 29);

        Assert.IsFalse(DataFreshness.IsStale(new DateOnly(2026, 11, 28), today));
        Assert.IsFalse(DataFreshness.IsStale(new DateOnly(2026, 11, 26), today));
        Assert.IsTrue(DataFreshness.IsStale(new DateOnly(2026, 11, 25), today));
    }
}
