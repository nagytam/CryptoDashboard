using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Markets;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

public static class TestCandles
{
    public static CoinPrice Candle(DateOnly date, decimal close) => new(date, close, close, close, close, 0);
}


[TestClass]
public class ExchangeSpreadTests
{
    [TestMethod]
    public void Between_PairsOnlyTheDaysBothExchangesHaveAndComparesToTheSecond()
    {
        var first = new[] { TestCandles.Candle(new DateOnly(2026, 1, 1), 101), TestCandles.Candle(new DateOnly(2026, 1, 2), 99), TestCandles.Candle(new DateOnly(2026, 1, 3), 50) };
        var second = new[] { TestCandles.Candle(new DateOnly(2026, 1, 1), 100), TestCandles.Candle(new DateOnly(2026, 1, 2), 100) };

        var points = ExchangeSpreadStatistics.Between(first, second);

        Assert.AreEqual(2, points.Count);
        Assert.AreEqual(1m, points[0].SpreadPercent);
        Assert.AreEqual(-1m, points[1].SpreadPercent);
    }

    [TestMethod]
    public void Between_SkipsAZeroSecondClose()
    {
        var first = new[] { TestCandles.Candle(new DateOnly(2026, 1, 1), 5) };
        var second = new[] { TestCandles.Candle(new DateOnly(2026, 1, 1), 0) };

        Assert.AreEqual(0, ExchangeSpreadStatistics.Between(first, second).Count);
    }

    [TestMethod]
    public void MeanAbsolutePercent_AveragesTheSizeNotTheDirection()
    {
        var points = new[]
        {
            new SpreadPoint(new DateOnly(2026, 1, 1), 101, 100, 1m),
            new SpreadPoint(new DateOnly(2026, 1, 2), 99, 100, -1m),
        };

        Assert.AreEqual(1m, ExchangeSpreadStatistics.MeanAbsolutePercent(points));
        Assert.IsNull(ExchangeSpreadStatistics.MeanAbsolutePercent([]));
    }

    [TestMethod]
    public void Window_KeepsTheDaysOfTheLastPeriodCountedFromTheLatest()
    {
        var points = Enumerable.Range(0, 10)
            .Select(day => new SpreadPoint(new DateOnly(2026, 1, 1).AddDays(day), 1, 1, 0))
            .ToList();

        Assert.AreEqual(4, ExchangeSpreadStatistics.Window(points, 3).Count);
        Assert.AreEqual(10, ExchangeSpreadStatistics.Window(points, null).Count);
    }
}

[TestClass]
public class RealReturnsTests
{
    private static IReadOnlyList<CoinPrice> Monthly(params (int Year, int Month, decimal Close)[] months) =>
        months.Select(month => TestCandles.Candle(new DateOnly(month.Year, month.Month, 28), month.Close)).ToList();

    private static IReadOnlyList<ConsumerPricePoint> Cpi(params (int Year, int Month, decimal Value)[] months) =>
        months.Select(month => new ConsumerPricePoint(new DateOnly(month.Year, month.Month, 1), month.Value)).ToList();

    [TestMethod]
    public void OverYears_RemovesTheInflationFromTheNominalReturn()
    {
        // The price doubles in a year while prices rise by 100%: no real gain.
        var months = RealReturnStatistics.Monthly(
            Monthly((2024, 12, 100m), (2025, 12, 200m)),
            Cpi((2024, 12, 300m), (2025, 12, 600m)));

        var real = RealReturnStatistics.OverYears(months, 1);

        Assert.IsNotNull(real);
        Assert.AreEqual(100m, real.Nominal, 0.0001m);
        Assert.AreEqual(100m, real.Inflation, 0.0001m);
        Assert.AreEqual(0m, real.Real, 0.0001m);
    }

    [TestMethod]
    public void OverYears_IsNullWhenTheEarlierMonthIsMissing()
    {
        var months = RealReturnStatistics.Monthly(
            Monthly((2025, 12, 200m)),
            Cpi((2025, 12, 600m)));

        Assert.IsNull(RealReturnStatistics.OverYears(months, 1));
    }

    [TestMethod]
    public void Monthly_LeavesOutMonthsWithoutAnIndexValue()
    {
        var months = RealReturnStatistics.Monthly(
            Monthly((2025, 1, 10m), (2025, 2, 11m)),
            Cpi((2025, 1, 300m)));

        Assert.AreEqual(1, months.Count);
        Assert.AreEqual(new DateOnly(2025, 1, 1), months[0].Date);
    }

    [TestMethod]
    public void Completed_LeavesOutTheOpenMonthOfTheDay()
    {
        var months = RealReturnStatistics.Monthly(
            Monthly((2026, 10, 100m), (2026, 11, 110m), (2026, 12, 111m)),
            Cpi((2026, 10, 300m), (2026, 11, 301m), (2026, 12, 302m)));

        var completed = RealReturnStatistics.Completed(months, new DateOnly(2026, 12, 4));

        Assert.AreEqual(2, completed.Count);
        Assert.AreEqual(new DateOnly(2026, 11, 1), completed[^1].Date);
    }

    [TestMethod]
    public void RealPrice_IsInTheMoneyOfTheLatestMonth()
    {
        var months = RealReturnStatistics.Monthly(
            Monthly((2025, 1, 100m), (2025, 2, 100m)),
            Cpi((2025, 1, 100m), (2025, 2, 200m)));

        var real = RealReturnStatistics.RealPrice(months);

        // The same nominal price in January is worth twice as much in February money.
        Assert.AreEqual(200m, real[0].Value, 0.0001m);
        Assert.AreEqual(100m, real[1].Value, 0.0001m);
    }
}

[TestClass]
public class MarketCorrelationsTests
{
    [TestMethod]
    public void MonthlyPercentChanges_UseTheLastValueOfEachConsecutiveMonth()
    {
        var points = new (DateOnly Date, decimal Value)[]
        {
            (new DateOnly(2026, 1, 5), 100m),
            (new DateOnly(2026, 1, 31), 110m),
            (new DateOnly(2026, 3, 15), 99m),
        };

        var changes = MarketCorrelations.MonthlyPercentChanges(points);

        // February is missing, so March has no change against it.
        Assert.AreEqual(0, changes.Count);
    }

    [TestMethod]
    public void MonthlyPercentChanges_ComputesTheChangeAgainstTheMonthBefore()
    {
        var points = new (DateOnly Date, decimal Value)[]
        {
            (new DateOnly(2026, 1, 31), 100m),
            (new DateOnly(2026, 2, 27), 110m),
        };

        var changes = MarketCorrelations.MonthlyPercentChanges(points);

        Assert.AreEqual(1, changes.Count);
        Assert.AreEqual(new DateOnly(2026, 2, 1), changes[0].Date);
        Assert.AreEqual(10m, changes[0].Value);
    }

    [TestMethod]
    public void MonthlyDifferences_AreInTheUnitsOfTheSeries()
    {
        var points = new (DateOnly Date, decimal Value)[]
        {
            (new DateOnly(2026, 1, 31), 4.0m),
            (new DateOnly(2026, 2, 28), 4.25m),
        };

        Assert.AreEqual(0.25m, MarketCorrelations.MonthlyDifferences(points)[0].Value);
    }

    [TestMethod]
    public void CompletedMonths_LeavesOutTheOpenMonthOfTheDay()
    {
        var points = new (DateOnly Date, decimal Value)[]
        {
            (new DateOnly(2026, 10, 1), 1m),
            (new DateOnly(2026, 11, 1), 2m),
            (new DateOnly(2026, 12, 1), 3m),
        };

        Assert.AreEqual(2, MarketCorrelations.CompletedMonths(points, new DateOnly(2026, 12, 4)).Count);
        Assert.AreEqual(3, MarketCorrelations.CompletedMonths(points, new DateOnly(2027, 1, 1)).Count);
    }

    [TestMethod]
    public void Since_KeepsThePointsOnOrAfterTheStart()
    {
        var points = new (DateOnly Date, decimal Value)[]
        {
            (new DateOnly(2025, 12, 1), 1m),
            (new DateOnly(2026, 1, 1), 2m),
        };

        Assert.AreEqual(1, MarketCorrelations.Since(points, new DateOnly(2026, 1, 1)).Count);
        Assert.AreEqual(2, MarketCorrelations.Since(points, null).Count);
    }
}
