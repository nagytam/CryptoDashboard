using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;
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

    [TestMethod]
    public void AllLive_IsNull_WhileAnyHoldingHasOnlyADailyClose()
    {
        var live = new Dictionary<string, LiveTick> { ["BTCUSDT"] = Tick("BTCUSDT", 120m) };
        var holdings = new[] { Held("BTCUSDT"), Held("ETHUSDT") };

        Assert.IsNull(PortfolioValue.AllLive(holdings, live));
    }

    [TestMethod]
    public void AllLive_ValuesEveryHoldingAtItsLivePrice()
    {
        var live = new Dictionary<string, LiveTick>
        {
            ["BTCUSDT"] = Tick("BTCUSDT", 120m),
            ["ETHUSDT"] = Tick("ETHUSDT", 10m),
        };

        Assert.AreEqual(260m, PortfolioValue.AllLive([Held("BTCUSDT"), Held("ETHUSDT")], live));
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
