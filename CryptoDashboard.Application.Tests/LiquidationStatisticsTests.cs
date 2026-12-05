using CryptoDashboard.Application.Derivatives;
using CryptoDashboard.Domain.Derivatives;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class LiquidationStatisticsTests
{
    private static readonly DateTime Noon = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void DailyTotals_AddsTheHoursOfEachDayForOneCoin()
    {
        IReadOnlyList<LiquidationBucket> rows =
        [
            new(Noon, "BTCUSDT", 100m, 10m, 0m),
            new(Noon.AddHours(3), "BTCUSDT", 200m, 5m, 20m),
            new(Noon.AddDays(1), "BTCUSDT", 100m, 0m, 7m),
            new(Noon, "ETHUSDT", 100m, 999m, 999m),
        ];

        var totals = LiquidationStatistics.DailyTotals(rows, "BTCUSDT");

        Assert.AreEqual(2, totals.Count);
        Assert.AreEqual(15m, totals[0].LongUsd);
        Assert.AreEqual(20m, totals[0].ShortUsd);
        Assert.AreEqual(7m, totals[1].TotalUsd);
    }

    [TestMethod]
    public void Heatmap_PutsEveryDollarInItsBandAndDay()
    {
        IReadOnlyList<LiquidationBucket> rows =
        [
            new(Noon, "BTCUSDT", 100m, 10m, 0m),
            new(Noon, "BTCUSDT", 300m, 0m, 5m),
            new(Noon.AddDays(1), "BTCUSDT", 300m, 2m, 0m),
        ];

        var heatmap = LiquidationStatistics.Heatmap(rows, "BTCUSDT", DateOnly.FromDateTime(Noon), 2);

        // Two bands over 100 to 300: the upper one first, then the lower one.
        Assert.AreEqual(2, heatmap.Bands.Count);
        Assert.AreEqual(200m, heatmap.Bands[0].Low);
        Assert.AreEqual(100m, heatmap.Bands[1].Low);
        Assert.AreEqual(2, heatmap.Dates.Count);

        Assert.AreEqual(5m, heatmap.Values[0][0], "the high price of the first day");
        Assert.AreEqual(2m, heatmap.Values[0][1], "the high price of the second day");
        Assert.AreEqual(10m, heatmap.Values[1][0], "the low price of the first day");
        Assert.AreEqual(0m, heatmap.Values[1][1]);
        Assert.AreEqual(10m, heatmap.Maximum);
    }

    [TestMethod]
    public void Heatmap_IsEmptyWithoutRowsForTheCoin()
    {
        var heatmap = LiquidationStatistics.Heatmap([], "BTCUSDT", DateOnly.MinValue, 20);

        Assert.AreEqual(0, heatmap.Dates.Count);
        Assert.AreEqual(0m, heatmap.Maximum);
    }
}
