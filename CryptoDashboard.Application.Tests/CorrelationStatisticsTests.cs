using CryptoDashboard.Application.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class CorrelationStatisticsTests
{
    private static List<(DateOnly Date, decimal Value)> Series(params decimal[] values) =>
        values.Select((value, i) => (new DateOnly(2020, 1, 1).AddMonths(i), value)).ToList();

    [TestMethod]
    public void Between_IsOneForSeriesThatMoveTogether()
    {
        var correlation = CorrelationStatistics.Between(Series(1, 2, 3, 4), Series(2, 4, 6, 8));

        Assert.AreEqual(4, correlation.Observations);
        Assert.IsTrue(Math.Abs(correlation.Coefficient!.Value - 1m) < 0.000001m);
    }

    [TestMethod]
    public void Between_IsMinusOneForSeriesThatMoveOpposite()
    {
        var correlation = CorrelationStatistics.Between(Series(1, 2, 3, 4), Series(8, 6, 4, 2));

        Assert.IsTrue(Math.Abs(correlation.Coefficient!.Value + 1m) < 0.000001m);
    }

    [TestMethod]
    public void Between_MatchesThePearsonCoefficient()
    {
        // Means are 2.5 each; the sums of products are 4, and the sums of squares are 5 each, so r = 4 / 5 = 0.8.
        var correlation = CorrelationStatistics.Between(Series(1, 2, 3, 4), Series(1, 3, 2, 4));

        Assert.IsTrue(Math.Abs(correlation.Coefficient!.Value - 0.8m) < 0.000001m);
    }

    [TestMethod]
    public void Between_UsesOnlyTheDatesBothSeriesShare()
    {
        var first = Series(1, 2, 3, 4, 5, 6);
        var second = Series(0, 0, 3, 4, 5, 6).Skip(2).ToList();

        var correlation = CorrelationStatistics.Between(first, second);

        Assert.AreEqual(4, correlation.Observations);
        Assert.IsTrue(Math.Abs(correlation.Coefficient!.Value - 1m) < 0.000001m);
    }

    [TestMethod]
    public void Between_IsNullWhenASeriesDoesNotChange()
    {
        Assert.IsNull(CorrelationStatistics.Between(Series(5, 5, 5, 5), Series(1, 2, 3, 4)).Coefficient);
    }

    [TestMethod]
    public void Between_IsNullWithTooFewSharedDates()
    {
        var correlation = CorrelationStatistics.Between(Series(1, 2), Series(1, 2));

        Assert.IsNull(correlation.Coefficient);
        Assert.AreEqual(2, correlation.Observations);
    }

    [TestMethod]
    public void YearOverYear_ComparesEachDateWithTheSameDateOneYearEarlier()
    {
        var points = new List<(DateOnly Date, decimal Value)>
        {
            (new DateOnly(2020, 1, 1), 100m),
            (new DateOnly(2020, 2, 1), 0m),
            (new DateOnly(2021, 1, 1), 110m),
            (new DateOnly(2021, 2, 1), 50m),
        };

        var growth = GrowthStatistics.YearOverYearPercent(points);

        // February 2021 is left out because February 2020 is zero, and the 2020 points have no earlier year in the data.
        Assert.AreEqual(1, growth.Count);
        Assert.AreEqual(new DateOnly(2021, 1, 1), growth[0].Date);
        Assert.AreEqual(10m, growth[0].Value);
    }

    [TestMethod]
    public void LastOfMonth_KeepsTheLastValueOfEachMonthOnTheFirstDay()
    {
        var daily = new List<(DateOnly Date, decimal Value)>
        {
            (new DateOnly(2021, 1, 5), 1m),
            (new DateOnly(2021, 1, 30), 2m),
            (new DateOnly(2021, 2, 2), 3m),
        };

        var monthly = GrowthStatistics.LastOfMonth(daily);

        Assert.AreEqual(2, monthly.Count);
        Assert.AreEqual((new DateOnly(2021, 1, 1), 2m), monthly[0]);
        Assert.AreEqual((new DateOnly(2021, 2, 1), 3m), monthly[1]);
    }
}
