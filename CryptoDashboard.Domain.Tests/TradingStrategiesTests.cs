using CryptoDashboard.Domain.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class IndicatorsTests
{
    [TestMethod]
    public void Sma_IsNaNUntilThePeriodIsFull()
    {
        var sma = Indicators.Sma([1, 2, 3, 4, 5], 3);

        Assert.IsTrue(double.IsNaN(sma[0]));
        Assert.IsTrue(double.IsNaN(sma[1]));
        CollectionAssert.AreEqual(new[] { 2.0, 3.0, 4.0 }, sma[2..]);
    }

    [TestMethod]
    public void Rsi_IsHundredWhenPricesOnlyRise()
    {
        var rsi = Indicators.Rsi([1, 2, 3, 4, 5], 2);

        Assert.AreEqual(100.0, rsi[2]);
        Assert.AreEqual(100.0, rsi[4]);
    }

    [TestMethod]
    public void Rsi_IsFiftyWhenPricesAreFlat()
    {
        Assert.AreEqual(50.0, Indicators.Rsi([5, 5, 5, 5], 2)[3]);
    }

    [TestMethod]
    public void Rsi_IsNaNWhenThereIsNotEnoughHistory()
    {
        foreach (var value in Indicators.Rsi([1, 2], 2)) Assert.IsTrue(double.IsNaN(value));
    }
}

[TestClass]
public class TradingStrategiesTests
{
    [TestMethod]
    public void BuyAndHold_IsAlwaysInvested()
    {
        foreach (var value in new BuyAndHoldStrategy().DesiredPositions(Candles.Closes(1m, 2m, 3m))) Assert.IsTrue(value);
    }

    [TestMethod]
    public void SmaCrossover_HoldsWhileTheFastAverageIsAboveTheSlowOne()
    {
        // With rising closes the 2-day average is above the 3-day average once both exist.
        var desired = new SmaCrossoverStrategy(2, 3).DesiredPositions(Candles.Closes(1m, 2m, 3m, 4m, 5m, 6m));

        CollectionAssert.AreEqual(new[] { false, false, true, true, true, true }, desired.ToArray());
    }

    [TestMethod]
    public void SmaCrossover_StaysOutWhenTheAveragesAreEqual()
    {
        foreach (var value in new SmaCrossoverStrategy(2, 3).DesiredPositions(Candles.Closes(5m, 5m, 5m, 5m))) Assert.IsFalse(value);
    }

    [TestMethod]
    public void SmaCrossover_NamesItselfWithItsPeriods()
    {
        Assert.AreEqual("SMA crossover (20/50)", new SmaCrossoverStrategy(20, 50).Name);
    }

    [TestMethod]
    [DataRow(0, 5)]
    [DataRow(5, 5)]
    public void SmaCrossover_RejectsInvalidPeriods(int fast, int slow) =>
        Assert.ThrowsExactly<ArgumentException>(() => new SmaCrossoverStrategy(fast, slow));

    [TestMethod]
    public void RsiMeanReversion_BuysBelowOversold_KeepsThePositionBetweenLevels_AndSellsAboveOverbought()
    {
        // The drop makes RSI 0, so it buys. The recovery gives RSI 50, which keeps the position.
        // The next rise gives RSI 75, which sells.
        var desired = new RsiMeanReversionStrategy(2, 30m, 70m).DesiredPositions(Candles.Closes(10m, 9m, 8m, 9m, 10m));

        CollectionAssert.AreEqual(new[] { false, false, true, true, false }, desired.ToArray());
    }

    [TestMethod]
    [DataRow(1, 30d, 70d)]
    [DataRow(14, 70d, 30d)]
    [DataRow(14, 0d, 70d)]
    [DataRow(14, 30d, 100d)]
    public void RsiMeanReversion_RejectsInvalidSettings(int period, double oversold, double overbought) =>
        Assert.ThrowsExactly<ArgumentException>(() => new RsiMeanReversionStrategy(period, (decimal)oversold, (decimal)overbought));
}
