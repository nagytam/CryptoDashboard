using CryptoDashboard.Domain.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class StrategyOptimizerTests
{
    [TestMethod]
    public void SmaSearchSpace_OnlyHoldsSlowAveragesLongerThanFast()
    {
        var space = StrategyOptimizer.SmaSearchSpace();

        Assert.IsNotEmpty(space);
        foreach (var parameters in space)
        {
            Assert.IsTrue(parameters.SlowPeriod > parameters.FastPeriod);
        }
    }

    [TestMethod]
    public void RsiSearchSpace_IsTheFullGrid()
    {
        // 29 periods, 7 buy levels and 7 sell levels.
        Assert.AreEqual(29 * 7 * 7, StrategyOptimizer.RsiSearchSpace().Count);
    }

    [TestMethod]
    public async Task OptimizeRsiAsync_EvaluatesEverySetAndRanksTheBestFirst()
    {
        var candles = Candles.Closes(100m, 95m, 90m, 96m, 104m, 110m, 102m, 98m, 105m, 120m, 115m, 109m, 130m);

        var report = await StrategyOptimizer.OptimizeRsiAsync(candles, null, 1000m, 0m, null);

        Assert.AreEqual(StrategyOptimizer.RsiSearchSpace().Count, report.Evaluated);
        Assert.AreEqual(StrategyOptimizer.TopCount, report.Top.Count);
        for (var i = 1; i < report.Top.Count; i++)
        {
            Assert.IsTrue(report.Top[i - 1].FinalValue >= report.Top[i].FinalValue);
        }
    }
}
