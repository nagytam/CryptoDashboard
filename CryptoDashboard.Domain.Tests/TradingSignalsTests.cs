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
