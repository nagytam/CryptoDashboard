using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class MarketCapitalizationTests
{
    private static CoinHistory Coin(string symbol, string name, params decimal[] closes)
    {
        var candles = closes
            .Select((close, i) => new CoinPrice(new DateOnly(2024, 1, 1).AddDays(i), close, close, close, close, 1m))
            .ToList();
        return new CoinHistory(symbol, name, candles);
    }

    [TestMethod]
    public void Compute_MultipliesTheLatestCloseBySupplyAndSortsLargestFirst()
    {
        var coins = new[]
        {
            Coin("ETHUSDT", "Ethereum", 3000m),
            Coin("BTCUSDT", "Bitcoin", 100m, 110m),
        };
        var supply = new Dictionary<string, decimal>
        {
            ["BTCUSDT"] = 10m,
            ["ETHUSDT"] = 100m,
        };

        var rows = MarketCapitalization.Compute(coins, supply);

        CollectionAssert.AreEqual(new[] { "ETHUSDT", "BTCUSDT" }, rows.Select(r => r.Symbol).ToArray());
        Assert.AreEqual(300_000m, rows[0].MarketCap);
        Assert.AreEqual(1_100m, rows[1].MarketCap);
        Assert.AreEqual(110m, rows[1].Price);
        Assert.AreEqual(10m, rows[1].CirculatingSupply);
    }

    [TestMethod]
    public void Compute_SharesAddUpToHundredPercent()
    {
        var coins = new[]
        {
            Coin("BTCUSDT", "Bitcoin", 1m),
            Coin("ETHUSDT", "Ethereum", 1m),
            Coin("SOLUSDT", "Solana", 1m),
        };
        var supply = new Dictionary<string, decimal>
        {
            ["BTCUSDT"] = 1m,
            ["ETHUSDT"] = 1m,
            ["SOLUSDT"] = 2m,
        };

        var rows = MarketCapitalization.Compute(coins, supply);

        Assert.AreEqual(100m, rows.Sum(r => r.SharePercent), 0.0000001m);
        Assert.AreEqual(50m, rows[0].SharePercent);
        Assert.AreEqual(25m, rows[1].SharePercent);
    }

    [TestMethod]
    public void Compute_SkipsCoinsWithoutSupplyOrCandles()
    {
        var coins = new[]
        {
            Coin("BTCUSDT", "Bitcoin", 100m),
            Coin("XRPUSDT", "XRP", 1m),
            new CoinHistory("ETHUSDT", "Ethereum", []),
        };
        var supply = new Dictionary<string, decimal>
        {
            ["BTCUSDT"] = 2m,
            ["ETHUSDT"] = 2m,
        };

        var rows = MarketCapitalization.Compute(coins, supply);

        Assert.AreEqual(1, rows.Count);
        Assert.AreEqual("BTCUSDT", rows[0].Symbol);
        Assert.AreEqual(200m, MarketCapitalization.Total(rows));
    }

    [TestMethod]
    public void Compute_ReportsTheTwentyFourHourChange()
    {
        var coins = new[] { Coin("BTCUSDT", "Bitcoin", 100m, 110m) };
        var supply = new Dictionary<string, decimal> { ["BTCUSDT"] = 1m };

        var rows = MarketCapitalization.Compute(coins, supply);

        Assert.AreEqual(10m, rows[0].Change24hPercent);
    }

    [TestMethod]
    public void Compute_WithAllZeroCapsGivesZeroShares()
    {
        var coins = new[] { Coin("BTCUSDT", "Bitcoin", 0m) };
        var supply = new Dictionary<string, decimal> { ["BTCUSDT"] = 1m };

        var rows = MarketCapitalization.Compute(coins, supply);

        Assert.AreEqual(0m, rows[0].SharePercent);
    }

    [TestMethod]
    public void Compact_UsesTrillionsBillionsAndMillions()
    {
        Assert.AreEqual("1.23T", PriceFormatting.Compact(1_234_000_000_000m));
        Assert.AreEqual("456.70B", PriceFormatting.Compact(456_700_000_000m));
        Assert.AreEqual("12.35M", PriceFormatting.Compact(12_345_678m));
        Assert.AreEqual("999", PriceFormatting.Compact(999m));
    }

    [TestMethod]
    public void History_SumsEachDayOldestFirst()
    {
        var coins = new[]
        {
            Coin("ETHUSDT", "Ethereum", 3000m, 3100m),
            Coin("BTCUSDT", "Bitcoin", 100m, 110m),
        };
        var supply = new Dictionary<string, IReadOnlyList<DatedSupply>>
        {
            ["BTCUSDT"] = [new DatedSupply(new DateOnly(2020, 1, 1), 10m)],
            ["ETHUSDT"] = [new DatedSupply(new DateOnly(2020, 1, 1), 100m)],
        };

        var history = MarketCapitalization.History(coins, supply);

        Assert.AreEqual(2, history.Count);
        Assert.AreEqual(new DateOnly(2024, 1, 1), history[0].Date);
        Assert.AreEqual(301_000m, history[0].Total);
        Assert.AreEqual(new DateOnly(2024, 1, 2), history[1].Date);
        Assert.AreEqual(311_100m, history[1].Total);
    }

    [TestMethod]
    public void History_OnlyCountsDaysWhereEveryCoinHasACandle()
    {
        var eth = Coin("ETHUSDT", "Ethereum", 3000m, 3100m, 3200m);
        var btc = new CoinHistory("BTCUSDT", "Bitcoin",
        [
            new CoinPrice(new DateOnly(2024, 1, 1), 100m, 100m, 100m, 100m, 1m),
            new CoinPrice(new DateOnly(2024, 1, 3), 120m, 120m, 120m, 120m, 1m),
        ]);
        var supply = new Dictionary<string, IReadOnlyList<DatedSupply>>
        {
            ["BTCUSDT"] = [new DatedSupply(new DateOnly(2020, 1, 1), 10m)],
            ["ETHUSDT"] = [new DatedSupply(new DateOnly(2020, 1, 1), 100m)],
        };

        var history = MarketCapitalization.History([eth, btc], supply);

        Assert.AreEqual(2, history.Count);
        Assert.AreEqual(new DateOnly(2024, 1, 1), history[0].Date);
        Assert.AreEqual(301_000m, history[0].Total);
        Assert.AreEqual(new DateOnly(2024, 1, 3), history[1].Date);
        Assert.AreEqual(321_200m, history[1].Total);
    }

    [TestMethod]
    public void History_IsEmptyWithoutTrackedCoins()
    {
        var coin = Coin("XYZUSDT", "Unknown", 1m);

        Assert.AreEqual(0, MarketCapitalization.History([coin], new Dictionary<string, IReadOnlyList<DatedSupply>>()).Count);
    }

    [TestMethod]
    public void History_LeavesOutCoinsWithoutSupplyHistory()
    {
        var btc = Coin("BTCUSDT", "Bitcoin", 100m, 110m);
        var eth = Coin("ETHUSDT", "Ethereum", 3000m, 3100m);
        var supply = new Dictionary<string, IReadOnlyList<DatedSupply>>
        {
            ["BTCUSDT"] = [new DatedSupply(new DateOnly(2020, 1, 1), 10m)],
        };

        var history = MarketCapitalization.History([btc, eth], supply);

        Assert.AreEqual(2, history.Count);
        Assert.AreEqual(1_000m, history[0].Total);
        Assert.AreEqual(1_100m, history[1].Total);
    }

    [TestMethod]
    public void History_UsesTheSupplyInEffectOnEachDay()
    {
        var btc = Coin("BTCUSDT", "Bitcoin", 100m, 100m, 100m);
        var supply = new Dictionary<string, IReadOnlyList<DatedSupply>>
        {
            ["BTCUSDT"] =
            [
                new DatedSupply(new DateOnly(2024, 1, 1), 10m),
                new DatedSupply(new DateOnly(2024, 1, 2), 20m),
            ],
        };

        var history = MarketCapitalization.History([btc], supply);

        Assert.AreEqual(1_000m, history[0].Total);
        Assert.AreEqual(2_000m, history[1].Total);
        Assert.AreEqual(2_000m, history[2].Total);
    }

    [TestMethod]
    public void History_DoesNotCountDaysBeforeTheFirstSupplyEntry()
    {
        var btc = Coin("BTCUSDT", "Bitcoin", 100m, 100m);
        var supply = new Dictionary<string, IReadOnlyList<DatedSupply>>
        {
            ["BTCUSDT"] = [new DatedSupply(new DateOnly(2024, 1, 2), 10m)],
        };

        var history = MarketCapitalization.History([btc], supply);

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual(new DateOnly(2024, 1, 2), history[0].Date);
    }
}
