using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Risk;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class RiskStatisticsTests
{
    private static readonly DateOnly Start = new(2025, 1, 1);

    private static CoinHistory Coin(params decimal[] closes)
    {
        var candles = closes
            .Select((close, index) => new CoinPrice(Start.AddDays(index), close, close, close, close, 1m))
            .ToList();
        return new CoinHistory("BTCUSDT", "Bitcoin", candles);
    }

    [TestMethod]
    public void For_FlatPrice_HasNoVolatilityDrawdownOrSharpeRatio()
    {
        var stats = RiskMeasures.For(Coin(Enumerable.Repeat(50m, 40).ToArray()), null, 4m);

        Assert.AreEqual(40, stats.Days);
        Assert.AreEqual(0m, stats.TotalReturnPercent);
        Assert.AreEqual(0m, stats.AnnualisedVolatilityPercent);
        Assert.AreEqual(0m, stats.MaxDrawdownPercent);
        Assert.IsNull(stats.SharpeRatio, "A coin that never moves has no Sharpe ratio.");
    }

    [TestMethod]
    public void For_RiseThenFall_ReportsTheLargestFallFromThePeak()
    {
        // The peak is 120 and the lowest later close is 60: a fall of half.
        var closes = new List<decimal> { 100m, 120m, 60m };
        closes.AddRange(Enumerable.Repeat(70m, 30));

        var stats = RiskMeasures.For(Coin(closes.ToArray()), null, 0m);

        Assert.AreEqual(-50m, stats.MaxDrawdownPercent);
    }

    [TestMethod]
    public void For_Volatility_IsTheSampleDeviationOfTheDailyReturnsScaledToAYear()
    {
        var closes = Enumerable.Range(0, 31).Select(i => i % 2 == 0 ? 100m : 101m).ToArray();
        var returns = Enumerable.Range(1, closes.Length - 1)
            .Select(i => (double)(closes[i] - closes[i - 1]) / (double)closes[i - 1])
            .ToList();
        var mean = returns.Average();
        var deviation = Math.Sqrt(returns.Sum(r => (r - mean) * (r - mean)) / (returns.Count - 1));
        var expected = deviation * Math.Sqrt(RiskMeasures.DaysPerYear) * 100d;

        var stats = RiskMeasures.For(Coin(closes), null, null);

        Assert.AreEqual(expected, (double)stats.AnnualisedVolatilityPercent!.Value, 1e-6);
    }

    [TestMethod]
    public void For_RisingPrice_HasAPositiveSharpeRatioThatFallsAsTheRiskFreeRateRises()
    {
        var closes = Enumerable.Range(0, 60).Select(i => 100m * (1m + 0.002m * i)).ToArray();
        var coin = Coin(closes);

        var lowRate = RiskMeasures.For(coin, null, 0m).SharpeRatio;
        var highRate = RiskMeasures.For(coin, null, 1000m).SharpeRatio;

        Assert.IsNotNull(lowRate);
        Assert.IsTrue(lowRate > 0m);
        Assert.IsTrue(highRate < lowRate);
    }

    [TestMethod]
    public void For_NoRiskFreeRate_LeavesOutTheSharpeRatio()
    {
        var closes = Enumerable.Range(0, 60).Select(i => 100m + i).ToArray();

        var stats = RiskMeasures.For(Coin(closes), null, null);

        Assert.IsNotNull(stats.AnnualisedVolatilityPercent);
        Assert.IsNull(stats.SharpeRatio);
    }

    [TestMethod]
    public void For_WindowKeepsTheLastDays()
    {
        var closes = Enumerable.Range(0, 100).Select(i => 10m + i).ToArray();

        var stats = RiskMeasures.For(Coin(closes), 30, 0m);

        Assert.AreEqual(30, stats.Days);
        Assert.AreEqual(Start.AddDays(70), stats.From);
        Assert.AreEqual(Start.AddDays(99), stats.To);
    }

    [TestMethod]
    public void For_TooFewCandles_ReportsTheDaysButNoStatistics()
    {
        var stats = RiskMeasures.For(Coin(1m, 2m, 3m, 4m, 5m), null, 0m);

        Assert.AreEqual(5, stats.Days);
        Assert.IsNull(stats.TotalReturnPercent);
        Assert.IsNull(stats.AnnualisedVolatilityPercent);
        Assert.IsNull(stats.MaxDrawdownPercent);
        Assert.IsNull(stats.SharpeRatio);
    }

    [TestMethod]
    public void DailyReturns_SkipsADayAfterAZeroClose()
    {
        var candles = Coin(0m, 5m, 10m).Candles;

        var returns = RiskMeasures.DailyReturns(candles);

        CollectionAssert.AreEqual(new[] { Start.AddDays(2) }, returns.Select(r => r.Date).ToArray());
        Assert.AreEqual(1m, returns[0].Return);
    }
}
