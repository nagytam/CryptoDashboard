using System.Reflection;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class PriceHistoryCsvTests
{
    [TestMethod]
    public void ParseLine_ReadsEveryColumn()
    {
        var candle = PriceHistoryCsv.ParseLine("2020-01-01;7200.17;7254.80;7174.00;7200.85;16792.97");

        Assert.AreEqual(new DateOnly(2020, 1, 1), candle.Date);
        Assert.AreEqual(7200.17m, candle.Open);
        Assert.AreEqual(7254.80m, candle.High);
        Assert.AreEqual(7174.00m, candle.Low);
        Assert.AreEqual(7200.85m, candle.Close);
        Assert.AreEqual(16792.97m, candle.Volume);
    }

    [TestMethod]
    public void ReadCandles_SkipsTheHeaderAndBlankLines()
    {
        var text = "Date;Open;High;Low;Close;Volume\n" +
                   "2020-01-01;1;2;0.5;1.5;10\n" +
                   "\n" +
                   "2020-01-02;1.5;2.5;1;2;11\n";

        var candles = PriceHistoryCsv.ReadCandles(new StringReader(text));

        Assert.AreEqual(2, candles.Count);
        Assert.AreEqual(new DateOnly(2020, 1, 2), candles[1].Date);
    }

    [TestMethod]
    public void ParseUpdatedUtc_ReadsTheRunTime_AsUtc()
    {
        var time = PriceHistoryCsv.ParseUpdatedUtc("2026-11-28 12:30:05 UTC");

        Assert.AreEqual(new DateTime(2026, 11, 28, 12, 30, 5, DateTimeKind.Utc), time);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("yesterday")]
    public void ParseUpdatedUtc_IsNullForTextThatIsNotATime(string? text)
    {
        Assert.IsNull(PriceHistoryCsv.ParseUpdatedUtc(text));
    }
}

[TestClass]
public class EmbeddedPriceHistoryTests
{
    [TestMethod]
    public void Coins_AreLoadedFromTheEmbeddedFiles_InTheirOrder()
    {
        var history = new EmbeddedPriceHistory();

        CollectionAssert.AreEqual(
            new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "ADAUSDT", "DOGEUSDT", "BCHUSDT", "DOTUSDT", "TRXUSDT", "LTCUSDT" },
            history.Coins.Select(coin => coin.Symbol).ToArray());
        Assert.AreEqual("Bitcoin", history.Coins[0].Name);
        foreach (var coin in history.Coins)
        {
            Assert.IsNotEmpty(coin.Candles);
        }
    }

    [TestMethod]
    public void CoinsFrom_LoadsEachDailySourceFromItsOwnFiles()
    {
        var history = new EmbeddedPriceHistory();

        var binance = history.CoinsFrom(PriceSources.BinanceDaily.Name);
        CollectionAssert.AreEqual(
            new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "ADAUSDT", "DOGEUSDT", "BCHUSDT", "DOTUSDT", "TRXUSDT", "LTCUSDT" },
            binance.Select(coin => coin.Symbol).ToArray());
        foreach (var coin in binance)
        {
            Assert.IsNotEmpty(coin.Candles);
        }

        // Each exchange quotes its own price, so the same coin differs between the two files.
        var yahooBtc = history.CoinsFrom(PriceSources.YahooFinance.Name).Single(coin => coin.Symbol == "BTCUSDT");
        var binanceBtc = binance.Single(coin => coin.Symbol == "BTCUSDT");
        Assert.AreNotEqual(yahooBtc.Latest!.Close, binanceBtc.Latest!.Close);
    }

    [TestMethod]
    public void CoinsFrom_LoadsTheCoinbaseDailySourceFromItsOwnFiles()
    {
        var history = new EmbeddedPriceHistory();

        var coinbase = history.CoinsFrom(PriceSources.CoinbaseDaily.Name);
        CollectionAssert.AreEqual(
            new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "ADAUSDT", "DOGEUSDT", "BCHUSDT", "DOTUSDT", "LTCUSDT" },
            coinbase.Select(coin => coin.Symbol).ToArray());
        foreach (var coin in coinbase)
        {
            Assert.IsNotEmpty(coin.Candles);
        }

        // Coinbase quotes the same USD pairs as Yahoo, but its own trades set the price, so the closes differ.
        var yahooBtc = history.CoinsFrom(PriceSources.YahooFinance.Name).Single(coin => coin.Symbol == "BTCUSDT");
        var coinbaseBtc = coinbase.Single(coin => coin.Symbol == "BTCUSDT");
        Assert.AreNotEqual(yahooBtc.Latest!.Close, coinbaseBtc.Latest!.Close);
    }

    [TestMethod]
    public void CoinsFrom_IsEmptyForAnUnknownSource()
    {
        Assert.IsEmpty(new EmbeddedPriceHistory().CoinsFrom("Nope"));
    }

    [TestMethod]
    public void LastUpdatedUtc_IsReadFromTheEmbeddedUpdatedFile()
    {
        Assert.IsNotNull(new EmbeddedPriceHistory().LastUpdatedUtc);
    }

    [TestMethod]
    public void WithoutEmbeddedFiles_TheHistoryIsEmpty()
    {
        // The core library carries none of the price files, so nothing is loaded.
        var history = new EmbeddedPriceHistory(typeof(object).Assembly);

        Assert.IsEmpty(history.Coins);
        Assert.IsNull(history.LastUpdatedUtc);
    }
}
