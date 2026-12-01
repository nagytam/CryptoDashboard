using CryptoDashboard.Application.Forecasting;
using CryptoDashboard.Domain.Forecasting;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Forecasting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class ForecastBacktestTests
{
    private static CoinHistory SyntheticCoin(int days)
    {
        // Deterministic oscillating closes, the same kind of series the forecaster tests use. Smooth paths make SDCA diverge.
        var start = new DateOnly(2024, 1, 1);
        var candles = Enumerable.Range(0, days)
            .Select(i =>
            {
                var close = 200m + 25m * (decimal)Math.Sin(i * 0.7) + 7.5m * (decimal)Math.Cos(i * 0.23);
                return new CoinPrice(start.AddDays(i), close, close * 1.01m, close * 0.99m, close, 1000m);
            })
            .ToList();
        return new CoinHistory("TESTUSDT", "Test", candles);
    }

    [TestMethod]
    public void Backtest_TestsTheLastNinetyDaysOutOfSample()
    {
        var coin = SyntheticCoin(400);
        var forecaster = new MlNetPriceForecaster();

        var result = forecaster.Backtest(coin, 7);

        Assert.IsNotNull(result);
        Assert.AreEqual(ForecastRules.BacktestDays, result.Forecasts);
        Assert.AreEqual(7, result.HorizonDays);
        Assert.AreEqual(coin.Latest!.Date, result.LastTarget);
        Assert.IsTrue(result.InsideBandPercent is >= 0 and <= 100);
        Assert.IsTrue(result.ModelErrorPercent >= 0 && result.NoChangeErrorPercent >= 0);
    }

    [TestMethod]
    public void Backtest_IsNullForAShortHistory()
    {
        Assert.IsNull(new MlNetPriceForecaster().Backtest(SyntheticCoin(120), 7));
    }

    [TestMethod]
    public void Backtest_RejectsAHorizonOutsideTheRange()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            new MlNetPriceForecaster().Backtest(SyntheticCoin(400), 0));
    }
}
