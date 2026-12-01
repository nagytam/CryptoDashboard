using CryptoDashboard.Domain.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class OptimalDefaultsTests
{
    [TestMethod]
    public void For_KnownCoin_ReturnsItsStoredDefaults()
    {
        var defaults = OptimalDefaults.For("BTCUSDT");

        Assert.IsNotNull(defaults);
        Assert.AreEqual(new SmaParameters(2, 35), defaults.SmaCrossover);
        Assert.AreEqual(new RsiParameters(23, 25m, 90m), defaults.RsiMeanReversion);
    }

    [TestMethod]
    public void For_UnknownCoin_ReturnsNull()
    {
        Assert.IsNull(OptimalDefaults.For("NOTACOINUSDT"));
    }

    [TestMethod]
    public void StoredDefaults_AreInsideTheSearchSpaces()
    {
        // A stored value outside the optimizer's grid could never have been the optimum it claims to be.
        var smaSpace = StrategyOptimizer.SmaSearchSpace();
        var rsiSpace = StrategyOptimizer.RsiSearchSpace();

        foreach (var symbol in OptimalDefaults.Symbols)
        {
            var defaults = OptimalDefaults.For(symbol)!;
            Assert.IsTrue(smaSpace.Contains(defaults.SmaCrossover), $"{symbol}: SMA defaults are outside the grid.");
            Assert.IsTrue(rsiSpace.Contains(defaults.RsiMeanReversion), $"{symbol}: RSI defaults are outside the grid.");
        }
    }

    [TestMethod]
    public void StoredDefaults_CanBeBuiltIntoStrategies()
    {
        foreach (var symbol in OptimalDefaults.Symbols)
        {
            var defaults = OptimalDefaults.For(symbol)!;

            _ = new SmaCrossoverStrategy(defaults.SmaCrossover.FastPeriod, defaults.SmaCrossover.SlowPeriod);
            _ = new RsiMeanReversionStrategy(
                defaults.RsiMeanReversion.Period,
                defaults.RsiMeanReversion.Oversold,
                defaults.RsiMeanReversion.Overbought);
        }
    }

    [TestMethod]
    public void AppliesTo_OnlyTheYahooFinanceHistory()
    {
        Assert.IsTrue(OptimalDefaults.AppliesTo("Yahoo Finance"));
        Assert.IsFalse(OptimalDefaults.AppliesTo("Binance Daily"));
        Assert.IsFalse(OptimalDefaults.AppliesTo("Coinbase Daily"));
        Assert.IsFalse(OptimalDefaults.AppliesTo(""));
    }
}
