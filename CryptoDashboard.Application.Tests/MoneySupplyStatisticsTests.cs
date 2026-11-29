using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class MoneySupplyStatisticsTests
{
    private static MoneySupplyHistory Series(params (DateOnly Date, decimal Value)[] points) =>
        new("TEST", "Test series", "billions of USD", points.Select(p => new MoneySupplyPoint(p.Date, p.Value)).ToList());

    [TestMethod]
    public void YearOverYearPercent_ComparesTheLatestValueWithTheValueOneYearEarlier()
    {
        var series = Series(
            (new DateOnly(2025, 1, 1), 100m),
            (new DateOnly(2025, 6, 1), 110m),
            (new DateOnly(2026, 1, 1), 125m));

        // One year before 2026-01-01 is 2025-01-01, whose value is 100.
        Assert.AreEqual(25m, MoneySupplyStatistics.YearOverYearPercent(series));
    }

    [TestMethod]
    public void YearOverYearPercent_UsesTheLastObservationOnOrBeforeOneYearEarlier()
    {
        var series = Series(
            (new DateOnly(2024, 12, 1), 80m),
            (new DateOnly(2025, 1, 1), 100m),
            (new DateOnly(2025, 6, 1), 110m),
            (new DateOnly(2025, 12, 1), 120m));

        // One year before 2025-12-01 is 2024-12-01, whose value is 80.
        Assert.AreEqual(50m, MoneySupplyStatistics.YearOverYearPercent(series));
    }

    [TestMethod]
    public void YearOverYearPercent_IsNullWithoutAYearOfHistory()
    {
        var series = Series((new DateOnly(2025, 1, 1), 100m), (new DateOnly(2025, 6, 1), 110m));

        Assert.IsNull(MoneySupplyStatistics.YearOverYearPercent(series));
    }

    [TestMethod]
    public void YearOverYearPercent_IsNullForAnEmptySeries()
    {
        Assert.IsNull(MoneySupplyStatistics.YearOverYearPercent(Series()));
    }
}
