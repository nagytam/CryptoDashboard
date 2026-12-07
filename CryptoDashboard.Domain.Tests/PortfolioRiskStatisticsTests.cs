using CryptoDashboard.Domain.Risk;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PortfolioRiskStatisticsTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);

    private static List<(DateOnly Date, decimal Return)> Returns(params decimal[] daily) =>
        daily.Select((value, index) => (Start.AddDays(index), value)).ToList();

    private static List<(DateOnly Date, decimal Return)> Repeat(int count, decimal value) =>
        Returns(Enumerable.Repeat(value, count).ToArray());

    [TestMethod]
    public void For_ConstantDailyReturns_CompoundsTheReturnAndHasNoVolatility()
    {
        var stats = PortfolioRisk.For(Repeat(30, 0.01m), null, 0m);

        Assert.AreEqual(30, stats.Days);
        AssertNear(34.78m, stats.TotalReturnPercent, 0.01m);
        Assert.AreEqual(0m, stats.AnnualisedVolatilityPercent, "Floating-point noise must not show as volatility");
        Assert.IsNull(stats.SharpeRatio, "A series with no volatility has no Sharpe ratio");
    }

    [TestMethod]
    public void For_TooFewDays_LeavesEveryMeasureOut()
    {
        var stats = PortfolioRisk.For(Repeat(10, 0.01m), null, 0m);

        Assert.IsNull(stats.TotalReturnPercent);
        Assert.IsNull(stats.AnnualisedVolatilityPercent);
        Assert.IsNull(stats.MaxDrawdownPercent);
        Assert.IsNull(stats.ValueAtRiskPercent);
    }

    [TestMethod]
    public void For_AWindow_UsesTheLastDaysOnly()
    {
        var daily = Enumerable.Repeat(0m, 70).Concat(Enumerable.Repeat(0.01m, 30)).ToArray();

        var window = PortfolioRisk.For(Returns(daily), 30, 0m);
        var all = PortfolioRisk.For(Returns(daily), null, 0m);

        Assert.AreEqual(30, window.Days);
        AssertNear(34.78m, window.TotalReturnPercent, 0.01m);
        Assert.AreEqual(100, all.Days);
        AssertNear(34.78m, all.TotalReturnPercent, 0.01m);
        Assert.AreEqual(Start.AddDays(70), window.From);
    }

    [TestMethod]
    public void For_AFallFromAPeak_GivesTheLargestFall()
    {
        // The value rises by 10%, then halves, then stays flat: the largest fall is from 1.1 to 0.55, half.
        var daily = new List<decimal> { 0.10m, -0.50m };
        daily.AddRange(Enumerable.Repeat(0m, 28));

        var stats = PortfolioRisk.For(Returns(daily.ToArray()), null, 0m);

        AssertNear(-50m, stats.MaxDrawdownPercent, 0.01m);
    }

    [TestMethod]
    public void ValueAtRisk_IsTheLossOnTheWorstFivePercentOfDays()
    {
        // Thirty days: three losses of 4%, the rest 1% gains. The 5% tail is the worst single day, a loss of 4%.
        var daily = Enumerable.Repeat(0.01m, 27).Concat(Enumerable.Repeat(-0.04m, 3)).ToArray();

        var stats = PortfolioRisk.For(Returns(daily), null, 0m);

        AssertNear(4m, stats.ValueAtRiskPercent, 0.0001m);
    }

    [TestMethod]
    public void ValueAtRisk_IsZeroWhenTheWorstDaysAreNotLosses()
    {
        var stats = PortfolioRisk.For(Repeat(30, 0.01m), null, 0m);

        Assert.AreEqual(0m, stats.ValueAtRiskPercent);
    }

    [TestMethod]
    public void For_WithARiskFreeRate_GivesASharpeRatio()
    {
        var daily = Enumerable.Range(0, 30).Select(day => day % 2 == 0 ? 0.02m : -0.01m).ToArray();

        var stats = PortfolioRisk.For(Returns(daily), null, 4m);

        Assert.IsNotNull(stats.SharpeRatio);
        Assert.IsNotNull(stats.AnnualisedVolatilityPercent);
        Assert.IsTrue(stats.SharpeRatio > 0m, "A mean return above the risk-free rate has a positive Sharpe ratio");
    }

    [TestMethod]
    public void For_NoReturns_IsEmpty()
    {
        var stats = PortfolioRisk.For([], null, 0m);

        Assert.AreEqual(0, stats.Days);
        Assert.IsNull(stats.TotalReturnPercent);
    }

    private static void AssertNear(decimal expected, decimal? actual, decimal tolerance)
    {
        Assert.IsNotNull(actual, "The measure should have a value");
        Assert.IsTrue(Math.Abs(expected - actual.Value) <= tolerance, $"Expected {expected} but was {actual}");
    }
}
