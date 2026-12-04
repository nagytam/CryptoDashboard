using CryptoDashboard.Application.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class TopCorrelationsTests
{
    private static List<(DateOnly Date, decimal Value)> Series(params decimal[] values) =>
        values.Select((value, i) => (new DateOnly(2020, 1, 1).AddDays(i), value)).ToList();

    [TestMethod]
    public void Rank_ListsThePositiveAndNegativePairsStrongestFirst()
    {
        var series = new List<NamedSeries>
        {
            new("A", Series(1, 2, 3, 4, 5)),
            new("B", Series(2, 4, 6, 8, 10)),   // moves with A: +1
            new("C", Series(5, 4, 3, 2, 1)),    // moves against A: -1
            new("D", Series(1, 3, 2, 4, 3)),    // loosely with A
        };

        var leaders = TopCorrelations.Rank(series, 5);

        Assert.AreEqual("A", leaders.Positive[0].First);
        Assert.AreEqual("B", leaders.Positive[0].Second);
        Assert.IsTrue(Math.Abs(leaders.Positive[0].Coefficient - 1m) < 0.000001m);
        Assert.AreEqual("A", leaders.Negative[0].First);
        Assert.AreEqual("C", leaders.Negative[0].Second);
        Assert.IsTrue(Math.Abs(leaders.Negative[0].Coefficient + 1m) < 0.000001m);

        // The positive list is sorted from the largest coefficient down, the negative list from the smallest up.
        CollectionAssert.AreEqual(leaders.Positive.OrderByDescending(p => p.Coefficient).ToList(), leaders.Positive.ToList());
        CollectionAssert.AreEqual(leaders.Negative.OrderBy(p => p.Coefficient).ToList(), leaders.Negative.ToList());
    }

    [TestMethod]
    public void Rank_KeepsOnlyTheRequestedNumberOfEachSign()
    {
        var series = new List<NamedSeries>
        {
            new("A", Series(1, 2, 3, 4, 5)),
            new("B", Series(2, 4, 6, 8, 10)),
            new("C", Series(1, 2, 3, 5, 4)),
            new("D", Series(5, 4, 3, 2, 1)),
            new("E", Series(5, 3, 4, 2, 1)),
        };

        var leaders = TopCorrelations.Rank(series, 2);

        Assert.AreEqual(2, leaders.Positive.Count);
        Assert.AreEqual(2, leaders.Negative.Count);
    }

    [TestMethod]
    public void Rank_LeavesOutPairsWithoutACoefficient()
    {
        var series = new List<NamedSeries>
        {
            new("A", Series(1, 2, 3, 4, 5)),
            new("Flat", Series(7, 7, 7, 7, 7)),       // never changes: no coefficient with anything
            new("Short", Series(1, 2)),                // too few shared dates
        };

        var leaders = TopCorrelations.Rank(series, 5);

        Assert.AreEqual(0, leaders.Positive.Count);
        Assert.AreEqual(0, leaders.Negative.Count);
    }

    [TestMethod]
    public void Rank_IsEmptyWithFewerThanTwoSeries()
    {
        var leaders = TopCorrelations.Rank([new NamedSeries("A", Series(1, 2, 3, 4))], 5);

        Assert.AreEqual(0, leaders.Positive.Count);
        Assert.AreEqual(0, leaders.Negative.Count);
    }

    [TestMethod]
    public void DailyChanges_ArePercentagesFromEachValueToTheNext()
    {
        var changes = TopCorrelations.DailyChanges(Series(100, 110, 99));

        Assert.AreEqual(2, changes.Count);
        Assert.AreEqual(new DateOnly(2020, 1, 2), changes[0].Date);
        Assert.IsTrue(Math.Abs(changes[0].Value - 10m) < 0.000001m);
        Assert.AreEqual(new DateOnly(2020, 1, 3), changes[1].Date);
        Assert.IsTrue(Math.Abs(changes[1].Value - (-10m)) < 0.000001m);
    }

    [TestMethod]
    public void DailyChanges_SkipAStepFromAZeroValue()
    {
        var changes = TopCorrelations.DailyChanges(Series(0, 5, 10));

        Assert.AreEqual(1, changes.Count);
        Assert.AreEqual(new DateOnly(2020, 1, 3), changes[0].Date);
        Assert.IsTrue(Math.Abs(changes[0].Value - 100m) < 0.000001m);
    }
}
