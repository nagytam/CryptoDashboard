using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class CandleRulesTests
{
    [TestMethod]
    public void MissingRanges_IsEmpty_ForConsecutiveDays()
    {
        var dates = new[] { new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 2), new DateOnly(2024, 1, 3) };

        CollectionAssert.AreEqual(Array.Empty<(DateOnly From, DateOnly To)>(), CandleRules.MissingRanges(dates).ToArray());
    }

    [TestMethod]
    public void MissingRanges_ReportsEachGapAsAnInclusiveRange()
    {
        var dates = new[]
        {
            new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 4), new DateOnly(2024, 1, 5), new DateOnly(2024, 1, 9),
        };

        var ranges = CandleRules.MissingRanges(dates);

        Assert.AreEqual(2, ranges.Count);
        Assert.AreEqual((new DateOnly(2024, 1, 2), new DateOnly(2024, 1, 3)), ranges[0]);
        Assert.AreEqual((new DateOnly(2024, 1, 6), new DateOnly(2024, 1, 8)), ranges[1]);
    }

    [TestMethod]
    public void MissingRanges_SortsAndIgnoresDuplicates()
    {
        var dates = new[] { new DateOnly(2024, 1, 3), new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 1) };

        Assert.AreEqual((new DateOnly(2024, 1, 2), new DateOnly(2024, 1, 2)), CandleRules.MissingRanges(dates).Single());
    }

    [TestMethod]
    public void Problem_AcceptsAConsistentCandle()
    {
        Assert.IsNull(CandleRules.Problem(100m, 110m, 95m, 105m, 1000m));
    }

    [TestMethod]
    public void Problem_AcceptsOpenAndCloseOnTheBoundaries()
    {
        Assert.IsNull(CandleRules.Problem(95m, 110m, 95m, 110m, 0m));
    }

    [TestMethod]
    public void Problem_RejectsACloseBelowTheLow()
    {
        // The shape of the ADA row for 2026-11-28 that was in the committed data.
        Assert.AreEqual(
            "the close is outside the low-to-high range",
            CandleRules.Problem(0.14826556m, 0.14875747m, 0.14485002m, 0.14463m, 113027340m));
    }

    [TestMethod]
    public void Problem_RejectsAnOpenAboveTheHigh()
    {
        Assert.AreEqual("the open is outside the low-to-high range", CandleRules.Problem(111m, 110m, 95m, 105m, 1m));
    }

    [TestMethod]
    public void Problem_RejectsLowAboveHigh()
    {
        Assert.AreEqual("the low is above the high", CandleRules.Problem(100m, 90m, 95m, 100m, 1m));
    }

    [TestMethod]
    public void Problem_RejectsNonPositivePrices()
    {
        Assert.AreEqual("a price is not positive", CandleRules.Problem(0m, 110m, 95m, 105m, 1m));
    }

    [TestMethod]
    public void Problem_RejectsNegativeVolume()
    {
        Assert.AreEqual("the volume is negative", CandleRules.Problem(100m, 110m, 95m, 105m, -1m));
    }

    [TestMethod]
    public void IsLargeMove_FlagsMovesAboveTheLimitInEitherDirection()
    {
        Assert.IsTrue(CandleRules.IsLargeMove(100m, 151m));
        Assert.IsTrue(CandleRules.IsLargeMove(100m, 49m));
    }

    [TestMethod]
    public void IsLargeMove_AllowsMovesAtOrBelowTheLimit()
    {
        Assert.IsFalse(CandleRules.IsLargeMove(100m, 150m));
        Assert.IsFalse(CandleRules.IsLargeMove(100m, 90m));
    }

    [TestMethod]
    public void IsLargeMove_IgnoresANonPositivePreviousClose()
    {
        Assert.IsFalse(CandleRules.IsLargeMove(0m, 100m));
    }
}
