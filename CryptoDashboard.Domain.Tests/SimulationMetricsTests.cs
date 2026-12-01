using CryptoDashboard.Domain.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class SimulationMetricsTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);

    private static List<EquityPoint> Days(int count, decimal value = 1000m) =>
        Enumerable.Range(0, count).Select(i => new EquityPoint(Start.AddDays(i), value)).ToList();

    private static SimulatedTrade Buy(int day, decimal amount, decimal fee) =>
        new(Start.AddDays(day), TradeSide.Buy, 1m, amount / 1m, amount, amount, fee);

    private static SimulatedTrade Sell(int day, decimal amount, decimal fee) =>
        new(Start.AddDays(day), TradeSide.Sell, 1m, amount, amount, amount - fee, fee);

    private static SimulationResult Result(decimal initial, decimal final, List<SimulatedTrade> trades, List<EquityPoint> equity) =>
        new("Test", initial, final, (final - initial) / initial * 100m, 0m, trades, equity);

    [TestMethod]
    public void BuyAndHold_IsInTheMarketEveryDayAndHasNoClosedTrades()
    {
        var result = Result(1000m, 1200m, [Buy(0, 990m, 10m)], Days(10));

        var metrics = SimulationMetrics.For(result);

        Assert.AreEqual(100m, metrics.TimeInMarketPercent);
        Assert.AreEqual(0, metrics.ClosedTrades);
        Assert.AreEqual(0, metrics.WinningTrades);
    }

    [TestMethod]
    public void TimeInMarket_CountsTheDaysHeldBetweenABuyAndTheSell()
    {
        // Bought on day 2, sold on day 7: days 2 to 6 are held, which is 5 of the 10 days.
        var result = Result(1000m, 1000m, [Buy(2, 990m, 10m), Sell(7, 990m, 10m)], Days(10));

        Assert.AreEqual(50m, SimulationMetrics.For(result).TimeInMarketPercent);
    }

    [TestMethod]
    public void WinningTrades_CountsRoundTripsThatMadeMoneyAfterFees()
    {
        // Win: the sell proceeds after fee (1188) exceed the buy cost including fee (1000).
        // Loss: the sell proceeds after fee (891) are below the buy cost (1000).
        var trades = new List<SimulatedTrade>
        {
            Buy(0, 990m, 10m), Sell(3, 1200m, 12m),
            Buy(5, 990m, 10m), Sell(8, 900m, 9m),
        };

        var metrics = SimulationMetrics.For(Result(1000m, 1000m, trades, Days(10)));

        Assert.AreEqual(2, metrics.ClosedTrades);
        Assert.AreEqual(1, metrics.WinningTrades);
    }

    [TestMethod]
    public void WinningTrades_DoesNotCountAnOpenPosition()
    {
        var metrics = SimulationMetrics.For(Result(1000m, 1200m, [Buy(0, 990m, 10m)], Days(10)));

        Assert.AreEqual(0, metrics.ClosedTrades);
    }

    [TestMethod]
    public void AnnualisedReturn_CompoundsTheReturnOverTheDays()
    {
        // Doubling in 400 days: 2^(365.25/400) - 1, about 88.3% a year.
        var equity = Days(401);
        equity[^1] = equity[^1] with { Value = 2000m };
        var metrics = SimulationMetrics.For(Result(1000m, 2000m, [], equity));

        Assert.IsNotNull(metrics.AnnualisedReturnPercent);
        Assert.AreEqual(88.3m, metrics.AnnualisedReturnPercent.Value, 0.1m);
    }

    [TestMethod]
    public void AnnualisedReturn_IsNullForAShortPeriod()
    {
        var metrics = SimulationMetrics.For(Result(1000m, 1100m, [], Days(10)));

        Assert.IsNull(metrics.AnnualisedReturnPercent);
    }

    [TestMethod]
    public void TimeInMarket_IsZeroWithoutEquityPoints()
    {
        Assert.AreEqual(0m, SimulationMetrics.For(Result(1000m, 1000m, [], [])).TimeInMarketPercent);
    }
}
