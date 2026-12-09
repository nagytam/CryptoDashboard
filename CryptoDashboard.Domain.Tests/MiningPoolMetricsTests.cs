using CryptoDashboard.Domain.Mining;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class MiningPoolMetricsTests
{
    private static readonly DateOnly Day = new(2026, 12, 8);

    [TestMethod]
    public void Shares_AreTheBlocksOfTheDayAsPercentLargestFirst()
    {
        IReadOnlyList<MiningPoolDay> rows =
        [
            new(Day, "Small", 20),
            new(Day, "Big", 50),
            new(Day, "Middle", 30),
        ];

        var shares = MiningPoolMetrics.Shares(rows, Day);

        CollectionAssert.AreEqual(new[] { "Big", "Middle", "Small" }, shares.Select(share => share.Pool).ToArray());
        CollectionAssert.AreEqual(new[] { 50m, 30m, 20m }, shares.Select(share => share.SharePercent).ToArray());
    }

    [TestMethod]
    public void Shares_IgnoreOtherDaysAndPoolsWithoutBlocks()
    {
        IReadOnlyList<MiningPoolDay> rows =
        [
            new(Day.AddDays(-1), "Other day", 90),
            new(Day, "Zero", 0),
            new(Day, "Only", 10),
        ];

        var shares = MiningPoolMetrics.Shares(rows, Day);

        Assert.AreEqual(1, shares.Count);
        Assert.AreEqual(100m, shares[0].SharePercent);
    }

    [TestMethod]
    public void Shares_AreEmptyForADayWithoutRows()
    {
        Assert.AreEqual(0, MiningPoolMetrics.Shares([], Day).Count);
    }

    [TestMethod]
    public void TopShare_SumsTheLargestPools()
    {
        var shares = MiningPoolMetrics.Shares(
            [new(Day, "A", 50), new(Day, "B", 30), new(Day, "C", 20)],
            Day);

        Assert.AreEqual(80m, MiningPoolMetrics.TopShare(shares, 2));
        Assert.AreEqual(100m, MiningPoolMetrics.TopShare(shares, 10));
        Assert.AreEqual(0m, MiningPoolMetrics.TopShare(shares, 0));
    }

    [TestMethod]
    public void NakamotoCoefficient_IsTheFewestPoolsWithMoreThanHalfTheBlocks()
    {
        var concentrated = MiningPoolMetrics.Shares([new(Day, "A", 60), new(Day, "B", 20), new(Day, "C", 20)], Day);
        var even = MiningPoolMetrics.Shares(Enumerable.Range(0, 10).Select(i => new MiningPoolDay(Day, $"P{i}", 1)).ToList(), Day);

        Assert.AreEqual(1, MiningPoolMetrics.NakamotoCoefficient(concentrated));
        Assert.AreEqual(6, MiningPoolMetrics.NakamotoCoefficient(even));
        Assert.AreEqual(0, MiningPoolMetrics.NakamotoCoefficient([]));
    }

    [TestMethod]
    public void NakamotoCoefficient_ExactlyHalfIsNotAMajority()
    {
        var halves = MiningPoolMetrics.Shares([new(Day, "A", 50), new(Day, "B", 50)], Day);

        Assert.AreEqual(2, MiningPoolMetrics.NakamotoCoefficient(halves));
    }
}
