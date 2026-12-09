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
    public void NextLevels_IsEmptyForCoinWithoutDefaults()
    {
        var coin = new CoinHistory("FOOUSDT", "Foo", Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m));

        var levels = TradingSignals.NextLevelsForOptimalDefaults(coin);

        Assert.AreEqual(new NextLevels(Holding: false, Buy: null, Sell: null), levels);
    }

    [TestMethod]
    public void NextLevels_ShowsOnlyTheSideThatWouldChangeTheDecision()
    {
        var closes = Enumerable.Range(0, 120).Select(i => 100m + (i % 17) * 3m - (i % 5) * 2m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());
        var current = closes[^1];

        var levels = TradingSignals.NextLevelsForOptimalDefaults(coin);

        // The holding state is the strategy's position at the latest close, so the levels follow from it.
        var rsi = OptimalDefaults.For("BTCUSDT")!.RsiMeanReversion;
        var holding = new RsiMeanReversionStrategy(rsi.Period, rsi.Oversold, rsi.Overbought).DesiredPositions(coin.Candles)[^1];
        Assert.AreEqual(holding, levels.Holding);
        if (holding)
        {
            Assert.IsNull(levels.Buy);
            Assert.IsNotNull(levels.Sell);
            Assert.AreEqual(TradeSide.Sell, levels.Sell.Side);
            Assert.IsTrue(levels.Sell.TriggerClose >= current, $"sell {levels.Sell.TriggerClose} below {current}");
        }
        else
        {
            Assert.IsNull(levels.Sell);
            Assert.IsNotNull(levels.Buy);
            Assert.AreEqual(TradeSide.Buy, levels.Buy.Side);
            Assert.IsTrue(levels.Buy.TriggerClose <= current, $"buy {levels.Buy.TriggerClose} above {current}");
        }
    }

    [TestMethod]
    public void NextLevels_LevelsAreTheCloseWhereRsiCrossesTheStoredThresholds()
    {
        // Falling every day: the strategy buys and holds the coin, so the level to check is the sell.
        var closes = Enumerable.Range(0, 60).Select(i => 100m - i * 0.5m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());

        var levels = TradingSignals.NextLevelsForOptimalDefaults(coin);

        var rsi = OptimalDefaults.For("BTCUSDT")!.RsiMeanReversion;
        double RsiAt(decimal close) =>
            Indicators.Rsi([.. closes.Select(c => (double)c), (double)close], rsi.Period)[^1];
        Assert.IsTrue(levels.Holding);
        Assert.IsTrue(RsiAt(levels.Sell!.TriggerClose) > (double)rsi.Overbought);
        // The level is the crossing itself: a close just below it leaves RSI at or under the overbought level.
        Assert.IsTrue(RsiAt(levels.Sell.TriggerClose - 0.01m) <= (double)rsi.Overbought);
    }

    [TestMethod]
    public void NextLevels_IsNotHoldingAndHasNoSellWhenRsiIsAlreadyOverbought()
    {
        // Rising every day: the RSI is 100, the strategy never buys, so there is no sell to show. The buy lies at or below the close.
        var closes = Enumerable.Range(0, 60).Select(i => 100m + i * 0.5m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());

        var levels = TradingSignals.NextLevelsForOptimalDefaults(coin);

        Assert.IsFalse(levels.Holding);
        Assert.IsNull(levels.Sell);
        Assert.IsNotNull(levels.Buy);
        Assert.IsTrue(levels.Buy.TriggerClose <= closes[^1]);
    }

    [TestMethod]
    public void NextLevels_IsHoldingAndHasNoBuyWhenRsiIsAlreadyOversold()
    {
        // Falling every day: the RSI is 0, so the strategy buys on the last day and is holding the coin. No buy is shown.
        var closes = Enumerable.Range(0, 60).Select(i => 100m - i * 0.5m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());

        var levels = TradingSignals.NextLevelsForOptimalDefaults(coin);

        Assert.IsTrue(levels.Holding);
        Assert.IsNull(levels.Buy);
        Assert.IsNotNull(levels.Sell);
        Assert.IsTrue(levels.Sell.TriggerClose >= closes[^1]);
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
