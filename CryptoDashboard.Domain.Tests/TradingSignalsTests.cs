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
    public void Next_IsTheBuyWhenOutOfTheMarketAtTheCloseThatCrossesTheAverages()
    {
        // Falling: the 2-day average (1.5) is below the 3-day average (2). Tomorrow's close above 3 makes the 2-day
        // average the higher one, so that close is the trigger.
        var next = TradingSignals.Next("FOOUSDT", Candles.Closes(3m, 2m, 1m), new SmaCrossoverStrategy(2, 3));

        Assert.IsNotNull(next);
        Assert.AreEqual(TradeSide.Buy, next.Side);
        Assert.IsTrue(Math.Abs(next.TriggerClose - 3m) < 0.0001m, $"trigger was {next.TriggerClose}");
        Assert.AreEqual(1m, next.CurrentClose);
    }

    [TestMethod]
    public void Next_IsTheSellWhenInvestedAtTheCloseThatCrossesTheAverages()
    {
        // Rising: the 2-day average (5.5) is above the 3-day average (5). Tomorrow's close below 4 ends the trend.
        var next = TradingSignals.Next("FOOUSDT", Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m), new SmaCrossoverStrategy(2, 3));

        Assert.IsNotNull(next);
        Assert.AreEqual(TradeSide.Sell, next.Side);
        Assert.IsTrue(Math.Abs(next.TriggerClose - 4m) < 0.0001m, $"trigger was {next.TriggerClose}");
        Assert.IsTrue(next.PercentFromCurrent < 0m);
    }

    [TestMethod]
    public void Next_IsNullWhenTheStrategyNeverChangesItsDecision()
    {
        Assert.IsNull(TradingSignals.Next("FOOUSDT", Candles.Closes(1m, 2m, 3m), new BuyAndHoldStrategy()));
    }

    [TestMethod]
    public void NearestNextForOptimalDefaults_IsNullForCoinWithoutDefaults()
    {
        var coin = new CoinHistory("FOOUSDT", "Foo", Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m));

        Assert.IsNull(TradingSignals.NearestNextForOptimalDefaults(coin));
    }

    [TestMethod]
    public void NearestNextForOptimalDefaults_IsTheNearestTriggerOfTheStoredCoin()
    {
        var closes = Enumerable.Range(0, 120).Select(i => 100m + (i % 17) * 3m - (i % 5) * 2m).ToList();
        var coin = new CoinHistory("BTCUSDT", "Bitcoin", closes.Select((c, i) => Candles.Day(i, c, c)).ToList());

        var nearest = TradingSignals.NearestNextForOptimalDefaults(coin);

        Assert.IsNotNull(nearest);
        Assert.AreEqual("BTCUSDT", nearest.Symbol);

        // The reported trigger is the close that really changes the decision of the strategy it belongs to.
        var strategy = new ITradingStrategy[] { new SmaCrossoverStrategy(2, 35), new RsiMeanReversionStrategy(29, 30m, 85m) }
            .Single(s => s.Name == nearest.StrategyName);
        var holding = strategy.DesiredPositions(coin.Candles)[^1];
        var extended = coin.Candles.Append(Candles.Day(coin.Candles.Count, nearest.TriggerClose, nearest.TriggerClose)).ToList();

        Assert.AreNotEqual(holding, strategy.DesiredPositions(extended)[^1]);
        Assert.AreEqual(holding ? TradeSide.Sell : TradeSide.Buy, nearest.Side);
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
