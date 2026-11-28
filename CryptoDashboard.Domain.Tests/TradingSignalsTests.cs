using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class TradingSignalsTests
{
    [TestMethod]
    public void Latest_IsTheBuyWhenTheStrategyBecomesInvested()
    {
        // The 2-day average crosses above the 3-day average on the third day (2024-01-03).
        var signal = TradingSignals.Latest(Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m), new SmaCrossoverStrategy(2, 3));

        Assert.AreEqual(new TradingSignal(new DateOnly(2024, 1, 3), TradeSide.Buy, 3m), signal);
    }

    [TestMethod]
    public void Latest_IsTheSellWhenTheStrategyLeavesTheMarket()
    {
        // Rising, then falling: the 2-day average drops below the 3-day average on 2024-01-08.
        var signal = TradingSignals.Latest(
            Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m, 5m, 4m, 3m, 2m, 1m),
            new SmaCrossoverStrategy(2, 3));

        Assert.AreEqual(new TradingSignal(new DateOnly(2024, 1, 8), TradeSide.Sell, 4m), signal);
    }

    [TestMethod]
    public void Latest_IsNullWhenTheStrategyNeverChangesItsDecision()
    {
        Assert.IsNull(TradingSignals.Latest(Candles.Closes(5m, 5m, 5m, 5m), new SmaCrossoverStrategy(2, 3)));
    }

    [TestMethod]
    public void Latest_IsNullForBuyAndHold()
    {
        Assert.IsNull(TradingSignals.Latest(Candles.Closes(1m, 2m, 3m), new BuyAndHoldStrategy()));
    }

    [TestMethod]
    public void NextBuyAndSell_IsNullForCoinWithoutDefaults()
    {
        var coin = new CoinHistory("FOOUSDT", "Foo", Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m));

        Assert.AreEqual((null, null), TradingSignals.NextBuyAndSellForOptimalDefaults(coin));
    }

    [TestMethod]
    public void NextBuyAndSell_BuyIsAtOrBelowAndSellAtOrAboveTheLatestClose()
    {
        var closes = Enumerable.Range(0, 120).Select(i => 100m + (i % 17) * 3m - (i % 5) * 2m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());
        var current = closes[^1];

        var (buy, sell) = TradingSignals.NextBuyAndSellForOptimalDefaults(coin);

        Assert.IsNotNull(buy);
        Assert.IsNotNull(sell);
        Assert.AreEqual(TradeSide.Buy, buy.Side);
        Assert.AreEqual(TradeSide.Sell, sell.Side);
        Assert.IsTrue(buy.TriggerClose <= current, $"buy {buy.TriggerClose} above {current}");
        Assert.IsTrue(sell.TriggerClose >= current, $"sell {sell.TriggerClose} below {current}");
    }

    [TestMethod]
    public void NextBuyAndSell_LevelsAreTheCloseWhereRsiCrossesTheStoredThresholds()
    {
        var closes = Enumerable.Range(0, 120).Select(i => 100m + (i % 17) * 3m - (i % 5) * 2m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());
        var (buy, sell) = TradingSignals.NextBuyAndSellForOptimalDefaults(coin);

        // BTCUSDT's stored RSI: period 29, oversold 30, overbought 85.
        double RsiAt(decimal close) =>
            Indicators.Rsi([.. closes.Select(c => (double)c), (double)close], 29)[^1];
        Assert.IsTrue(RsiAt(buy!.TriggerClose) < 30);
        Assert.IsTrue(RsiAt(sell!.TriggerClose) > 85);
    }

    [TestMethod]
    public void NextBuyAndSell_BuyIsNullWhenRsiIsAlreadyOversold()
    {
        // Falling every day: the RSI is 0, already below the oversold level, so no buy lies at or below the close.
        var closes = Enumerable.Range(0, 60).Select(i => 100m - i * 0.5m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());

        var (buy, sell) = TradingSignals.NextBuyAndSellForOptimalDefaults(coin);

        Assert.IsNull(buy);
        Assert.IsNotNull(sell);
        Assert.IsTrue(sell.TriggerClose >= closes[^1]);
    }

    [TestMethod]
    public void NextBuyAndSell_SellIsNullWhenRsiIsAlreadyOverbought()
    {
        // Rising every day: the RSI is 100, already above the overbought level, so no sell lies at or above the close.
        var closes = Enumerable.Range(0, 60).Select(i => 100m + i * 0.5m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());

        var (buy, sell) = TradingSignals.NextBuyAndSellForOptimalDefaults(coin);

        Assert.IsNull(sell);
        Assert.IsNotNull(buy);
        Assert.IsTrue(buy.TriggerClose <= closes[^1]);
    }

    [TestMethod]
    public void LatestForOptimalDefaults_SkipsCoinsWithoutStoredDefaults()
    {
        var coin = new CoinHistory("FOOUSDT", "Foo", Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m));

        CollectionAssert.AreEqual(Array.Empty<StrategySignal>(), TradingSignals.LatestForOptimalDefaults([coin]).ToArray());
    }

    [TestMethod]
    public void LatestForOptimalDefaults_ReportsEachStrategyOfAStoredCoin()
    {
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m));

        var signals = TradingSignals.LatestForOptimalDefaults([coin]);

        Assert.IsTrue(signals.Count <= 2);
        Assert.IsTrue(signals.All(s => s.Symbol == "BTCUSDT"));
        Assert.IsTrue(signals.Select(s => s.StrategyName).Distinct().Count() == signals.Count);
    }
}
