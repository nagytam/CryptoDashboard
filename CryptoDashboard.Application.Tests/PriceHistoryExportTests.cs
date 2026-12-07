using CryptoDashboard.Application.History;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class PriceHistoryRowsTests
{
    private static readonly PriceSource Source = new("Test source", "https://example.test/");

    [TestMethod]
    public void From_ReturnsTheCandlesInAscendingOrderWithTheCoinSymbolAndSource()
    {
        var coin = new CoinHistory("BTCUSDT", "Bitcoin",
        [
            new CoinPrice(new DateOnly(2024, 1, 1), 100, 110, 90, 100, 5),
            new CoinPrice(new DateOnly(2024, 1, 2), 101, 120, 95, 110, 7),
        ]);

        var rows = PriceHistoryRows.From(coin, Source);

        Assert.AreEqual(2, rows.Count);
        Assert.AreEqual(new DateOnly(2024, 1, 1), rows[0].Date);
        Assert.AreEqual("BTC", rows[0].Coin);
        Assert.AreEqual("Test source", rows[0].Source);
        Assert.AreEqual(110m, rows[1].Close);
        Assert.AreEqual(7m, rows[1].Volume);
    }

    [TestMethod]
    public void From_MeasuresTheChangeAgainstThePreviousClose()
    {
        var coin = new CoinHistory("ETHUSDT", "Ethereum",
        [
            new CoinPrice(new DateOnly(2024, 1, 1), 50, 50, 50, 100, 1),
            new CoinPrice(new DateOnly(2024, 1, 2), 100, 100, 100, 110, 1),
            new CoinPrice(new DateOnly(2024, 1, 3), 110, 110, 110, 99, 1),
        ]);

        var rows = PriceHistoryRows.From(coin, Source);

        Assert.IsNull(rows[0].ChangePercent);
        Assert.AreEqual(10m, rows[1].ChangePercent);
        Assert.AreEqual(-10m, rows[2].ChangePercent);
    }

    [TestMethod]
    public void From_LeavesTheChangeEmptyAfterAZeroClose()
    {
        var coin = new CoinHistory("XRPUSDT", "XRP",
        [
            new CoinPrice(new DateOnly(2024, 1, 1), 0, 0, 0, 0, 1),
            new CoinPrice(new DateOnly(2024, 1, 2), 1, 1, 1, 1, 1),
        ]);

        Assert.IsNull(PriceHistoryRows.From(coin, Source)[1].ChangePercent);
    }
}

[TestClass]
public class PriceHistoryExportTests
{
    [TestMethod]
    public void ToCsv_WritesTheHeaderAndOneLinePerRow()
    {
        var rows = new[]
        {
            new PriceHistoryRow(new DateOnly(2024, 1, 1), "BTC", "Yahoo Finance", 100.5m, 110m, 99m, 105m, null, 1234.5m),
            new PriceHistoryRow(new DateOnly(2024, 1, 2), "BTC", "Yahoo Finance", 105m, 111m, 104m, 110.25m, 4.7619m, 1000m),
        };

        var csv = PriceHistoryExport.ToCsv(rows);

        Assert.AreEqual(
            "Date,Coin,Source,Open,High,Low,Close,Change (%),Volume (coins)\r\n" +
            "2024-01-01,BTC,Yahoo Finance,100.5,110,99,105,,1234.5\r\n" +
            "2024-01-02,BTC,Yahoo Finance,105,111,104,110.25,4.7619,1000\r\n",
            csv);
    }

    [TestMethod]
    public void ToCsv_QuotesFieldsThatContainSeparatorsOrQuotes()
    {
        var rows = new[]
        {
            new PriceHistoryRow(new DateOnly(2024, 1, 1), "A,B", "Say \"hi\"", 1m, 1m, 1m, 1m, null, 1m),
        };

        var csv = PriceHistoryExport.ToCsv(rows);

        StringAssert.Contains(csv, "\r\n2024-01-01,\"A,B\",\"Say \"\"hi\"\"\",1,1,1,1,,1\r\n");
    }

    [TestMethod]
    public void ToCsv_WithoutRowsWritesOnlyTheHeader()
    {
        Assert.AreEqual("Date,Coin,Source,Open,High,Low,Close,Change (%),Volume (coins)\r\n", PriceHistoryExport.ToCsv([]));
    }

    [TestMethod]
    public void FileName_UsesTheCoinAndTheExtension()
    {
        Assert.AreEqual("BTC-price-history.xlsx", PriceHistoryExport.FileName("BTC", "xlsx"));
    }
}
