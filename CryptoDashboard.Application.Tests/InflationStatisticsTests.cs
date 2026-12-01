using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class InflationStatisticsTests
{
    private static ConsumerPriceHistory Series(params (DateOnly Date, decimal Value)[] points) =>
        new("TEST", "Test index", "index", points.Select(p => new ConsumerPricePoint(p.Date, p.Value)).ToList());

    [TestMethod]
    public void YearOverYearPercent_ComparesEachMonthWithTheSameMonthOneYearEarlier()
    {
        var series = Series(
            (new DateOnly(2025, 1, 1), 100m),
            (new DateOnly(2025, 2, 1), 101m),
            (new DateOnly(2026, 1, 1), 103m),
            (new DateOnly(2026, 2, 1), 104.03m));

        var rates = InflationStatistics.YearOverYearPercent(series);

        // Only 2026 months have a comparable month a year earlier.
        Assert.AreEqual(2, rates.Count);
        Assert.AreEqual(new DateOnly(2026, 1, 1), rates[0].Date);
        Assert.AreEqual(3m, rates[0].Value);
        Assert.AreEqual(3m, rates[1].Value);
    }

    [TestMethod]
    public void YearOverYearPercent_LeavesOutMonthsWithoutAComparableEarlierValue()
    {
        var series = Series(
            (new DateOnly(2025, 3, 1), 100m),
            (new DateOnly(2026, 2, 1), 110m));

        Assert.AreEqual(0, InflationStatistics.YearOverYearPercent(series).Count);
    }

    [TestMethod]
    public void YearOverYearPercent_SkipsAZeroEarlierValue()
    {
        var series = Series(
            (new DateOnly(2025, 1, 1), 0m),
            (new DateOnly(2026, 1, 1), 50m));

        Assert.AreEqual(0, InflationStatistics.YearOverYearPercent(series).Count);
    }
}
