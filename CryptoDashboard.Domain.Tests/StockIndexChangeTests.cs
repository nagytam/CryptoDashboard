using CryptoDashboard.Domain.StockIndices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class StockIndexChangeTests
{
    // Latest candle: 2026-12-03. Weekdays only, with a gap at 2026-11-30 (Monday) to show a missing day.
    private static readonly IReadOnlyList<StockIndexCandle> Candles =
    [
        new(new DateOnly(2025, 11, 28), 100m),
        new(new DateOnly(2026, 10, 2), 110m),
        new(new DateOnly(2026, 11, 2), 120m),
        new(new DateOnly(2026, 11, 26), 126m),
        new(new DateOnly(2026, 11, 27), 130m),
        new(new DateOnly(2026, 12, 1), 132m),
        new(new DateOnly(2026, 12, 2), 136m),
        new(new DateOnly(2026, 12, 3), 140m),
    ];

    [TestMethod]
    public void Day_ComparesWithThePreviousCandle()
    {
        Assert.AreEqual((140m - 136m) / 136m * 100m, StockIndexChange.ChangePercent(Candles, StockIndexTimeframe.Day));
    }

    [TestMethod]
    public void Day_SkipsTheWeekendAndHolidays()
    {
        // Monday 2026-12-07 after a Friday 2026-12-04 close: the previous candle is the Friday, not the Sunday.
        var candles = new List<StockIndexCandle>(Candles)
        {
            new(new DateOnly(2026, 12, 4), 141m),
            new(new DateOnly(2026, 12, 7), 147.6m),
        };

        Assert.AreEqual((147.6m - 141m) / 141m * 100m, StockIndexChange.ChangePercent(candles, StockIndexTimeframe.Day));
    }

    [TestMethod]
    public void Week_ComparesWithTheLastCandleOnOrBeforeSevenDaysAgo()
    {
        // 2026-11-26 is the last candle on or before 2026-11-26 (7 days before 2026-12-03).
        Assert.AreEqual((140m - 126m) / 126m * 100m, StockIndexChange.ChangePercent(Candles, StockIndexTimeframe.Week));
    }

    [TestMethod]
    public void Month_UsesTheCandleOnOrBeforeTheSameDayOneMonthAgo()
    {
        // 2026-11-03 has no candle, so the last one before it is 2026-11-02.
        Assert.AreEqual((140m - 120m) / 120m * 100m, StockIndexChange.ChangePercent(Candles, StockIndexTimeframe.Month));
    }

    [TestMethod]
    public void Year_UsesTheLastCandleOnOrBeforeAYearAgo()
    {
        // 2025-12-03 falls after the 2025-11-28 candle, which is the last one before it.
        Assert.AreEqual((140m - 100m) / 100m * 100m, StockIndexChange.ChangePercent(Candles, StockIndexTimeframe.Year));
    }

    [TestMethod]
    public void All_ComparesWithTheFirstCandle()
    {
        Assert.AreEqual((140m - 100m) / 100m * 100m, StockIndexChange.ChangePercent(Candles, StockIndexTimeframe.All));
    }

    [TestMethod]
    public void FiveYears_IsNullWhenTheHistoryDoesNotReachBackFarEnough()
    {
        Assert.IsNull(StockIndexChange.ChangePercent(Candles, StockIndexTimeframe.FiveYears));
    }

    [TestMethod]
    public void Quarter_IsNullWhenTheHistoryDoesNotReachBackFarEnough()
    {
        var candles = new List<StockIndexCandle>
        {
            new(new DateOnly(2026, 11, 20), 100m),
            new(new DateOnly(2026, 12, 3), 110m),
        };

        Assert.IsNull(StockIndexChange.ChangePercent(candles, StockIndexTimeframe.Quarter));
    }

    [TestMethod]
    public void ChangePercent_IsNullWithFewerThanTwoCandles()
    {
        var single = new List<StockIndexCandle> { new(new DateOnly(2026, 12, 3), 140m) };

        Assert.IsNull(StockIndexChange.ChangePercent(single, StockIndexTimeframe.All));
        Assert.IsNull(StockIndexChange.ChangePercent([], StockIndexTimeframe.Day));
    }

    [TestMethod]
    public void ChangePercent_IsNullForANonPositiveStart()
    {
        var candles = new List<StockIndexCandle>
        {
            new(new DateOnly(2026, 12, 2), 0m),
            new(new DateOnly(2026, 12, 3), 140m),
        };

        Assert.IsNull(StockIndexChange.ChangePercent(candles, StockIndexTimeframe.Day));
    }
}
