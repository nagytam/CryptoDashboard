using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Stocks;
using CryptoDashboard.Localization;
using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class PortfolioValueTests
{
    private static readonly Dictionary<string, CoinHistory> Coins = new(StringComparer.Ordinal)
    {
        ["BTCUSDT"] = new("BTCUSDT", "Bitcoin", [new CoinPrice(new DateOnly(2026, 11, 30), 100m, 100m, 100m, 100m, 1m)]),
    };

    private static LiveTick Tick(string symbol, decimal price) =>
        new(symbol, price, 0m, price, price, 0m, 0m, DateTime.UtcNow, "test");

    private static Holding Held(string symbol) => new(Guid.NewGuid(), symbol, 2m, null, null, null);

    private static Holding HeldStock(string symbol) => new(Guid.NewGuid(), symbol, 2m, null, null, null, Kind: HoldingKind.Stock);

    private static Holding Custom(decimal? manualPrice, string currency = "USD") => new(
        Guid.NewGuid(), "", 2m, null, null, null, Kind: HoldingKind.Fund, Name: "Index fund", ManualPrice: manualPrice, Currency: currency);

    // No exchange rates: enough for holdings priced in US dollars.
    private static readonly IReadOnlyList<ExchangeRateHistory> NoRates = [];

    // One US dollar buys 0.8 Swiss francs on the last day, so 10 francs are 12.5 dollars.
    private static readonly IReadOnlyList<ExchangeRateHistory> FrancRates =
    [
        new ExchangeRateHistory("USD", "CHF", "Swiss franc", [new ExchangeRatePoint(new DateOnly(2026, 11, 30), 0.8m)]),
    ];

    // A stock with one candle closing at the given price, as the stock data feed stores it.
    private static Stock StockClosing(string symbol, decimal close) => new(
        new StockFundamentals(1, symbol, "Known Stock", "SIX", "", "", null, null, null, "", new DateOnly(2026, 11, 30),
            new StockValuation(null, null, null, null, null, null, null, null, null, null),
            new StockFinancials(null, null, null, null, null, null, null, null, null)),
        [new CoinPrice(new DateOnly(2026, 11, 30), close, close, close, close, 1m)]);

    [TestMethod]
    public void AllLive_IsNull_WhileAnyHoldingHasOnlyADailyClose()
    {
        var live = new Dictionary<string, LiveTick> { ["BTCUSDT"] = Tick("BTCUSDT", 120m) };
        var holdings = new[] { Held("BTCUSDT"), Held("ETHUSDT") };

        Assert.IsNull(PortfolioValue.AllLive(holdings, Coins, live, NoRates));
    }

    [TestMethod]
    public void AllLive_ValuesEveryHoldingAtItsLivePrice()
    {
        var live = new Dictionary<string, LiveTick>
        {
            ["BTCUSDT"] = Tick("BTCUSDT", 120m),
            ["ETHUSDT"] = Tick("ETHUSDT", 10m),
        };

        Assert.AreEqual(260m, PortfolioValue.AllLive([Held("BTCUSDT"), Held("ETHUSDT")], Coins, live, NoRates));
    }

    [TestMethod]
    public void AllLive_CountsAStockAndACustomHoldingAtTheirCurrentPrice()
    {
        // The stock and the custom holding have no live price, but the coin is live, so the value is still on the live basis.
        var feed = PortfolioValue.Feed(Coins.Values, [StockClosing("NESN.SW", 50m)]);
        var live = new Dictionary<string, LiveTick> { ["BTCUSDT"] = Tick("BTCUSDT", 120m) };
        var holdings = new[] { Held("BTCUSDT"), HeldStock("NESN.SW"), Custom(10m) };

        // 2 x 120 for the coin, 2 x 50 for the stock, 2 x 10 for the custom holding.
        Assert.AreEqual(360m, PortfolioValue.AllLive(holdings, feed, live, NoRates));
    }

    [TestMethod]
    public void AllLive_IsNull_WhileACoinHasOnlyADailyClose_EvenWithAStock()
    {
        var feed = PortfolioValue.Feed(Coins.Values, [StockClosing("NESN.SW", 50m)]);

        Assert.IsNull(PortfolioValue.AllLive([Held("BTCUSDT"), HeldStock("NESN.SW")], feed, new Dictionary<string, LiveTick>(), NoRates));
    }

    [TestMethod]
    public void Price_OfAStockIsItsLatestCloseFromTheFeed()
    {
        var feed = PortfolioValue.Feed(Coins.Values, [StockClosing("NESN.SW", 50m)]);

        var price = PortfolioValue.Price(HeldStock("NESN.SW"), feed, new Dictionary<string, LiveTick>(), NoRates);

        Assert.IsNotNull(price);
        Assert.AreEqual(50m, price.Price);
        Assert.IsFalse(price.IsLive);
    }

    [TestMethod]
    public void Price_OfACustomHoldingIsTheManualPrice_AndNoneWhenThereIsNoneTyped()
    {
        var typed = PortfolioValue.Price(Custom(12.5m), Coins, new Dictionary<string, LiveTick>(), NoRates);
        var empty = PortfolioValue.Price(Custom(null), Coins, new Dictionary<string, LiveTick>(), NoRates);

        Assert.AreEqual(12.5m, typed!.Price);
        Assert.IsTrue(typed.IsManual);
        Assert.IsNull(empty);
    }

    [TestMethod]
    public void Price_OfACustomHoldingInFrancs_IsConvertedToDollarsAtTheLatestRate()
    {
        var price = PortfolioValue.Price(Custom(10m, "CHF"), Coins, new Dictionary<string, LiveTick>(), FrancRates);

        Assert.IsNotNull(price);
        Assert.AreEqual(12.5m, price.Price);
        Assert.IsTrue(price.IsManual);
    }

    [TestMethod]
    public void Price_OfACustomHoldingWithoutARateIsNone()
    {
        var price = PortfolioValue.Price(Custom(10m, "CHF"), Coins, new Dictionary<string, LiveTick>(), NoRates);

        Assert.IsNull(price);
    }

    [TestMethod]
    public void Prices_KeysACustomHoldingByItsIdSoTwoCustomHoldingsDoNotShareAPrice()
    {
        var first = Custom(10m);
        var second = Custom(20m);

        var prices = PortfolioValue.Prices([first, second], Coins, new Dictionary<string, LiveTick>(), NoRates);

        Assert.AreEqual(10m, prices[HoldingRules.PriceKey(first)].Price);
        Assert.AreEqual(20m, prices[HoldingRules.PriceKey(second)].Price);
    }

    [TestMethod]
    public void Feed_HoldsTheCoinsAndTheStocksWithACandle()
    {
        var feed = PortfolioValue.Feed(Coins.Values, [StockClosing("NESN.SW", 50m)]);

        CollectionAssert.AreEquivalent(new[] { "BTCUSDT", "NESN.SW" }, feed.Keys.ToArray());
        Assert.AreEqual("Known Stock", feed["NESN.SW"].Name);
    }

    [TestMethod]
    public void Price_FallsBackToTheDailyCloseWithoutATick()
    {
        var price = PortfolioValue.Price("BTCUSDT", Coins, new Dictionary<string, LiveTick>());

        Assert.IsNotNull(price);
        Assert.IsFalse(price.IsLive);
        Assert.AreEqual(100m, price.Price);
    }

    [TestMethod]
    public void DisplayPrice_KeepsTheGroupingOfANegativeAmount()
    {
        Languages.Apply("en");
        Assert.AreEqual(DisplayFormat.Price(1234.5m), DisplayFormat.Price(-1234.5m).TrimStart('-'));
    }
}
