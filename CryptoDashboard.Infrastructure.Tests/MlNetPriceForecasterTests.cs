using CryptoDashboard.Application.Forecasting;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Forecasting;
using CryptoDashboard.Infrastructure.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class MlNetPriceForecasterTests
{
    private static readonly DateOnly FirstDay = new(2024, 1, 1);

    [TestMethod]
    public void Forecast_ReturnsOnePointPerHorizonDay_OnConsecutiveDaysAfterTheLastCandle()
    {
        var coin = Coin(Enumerable.Range(0, 120).Select(i => 100m + i * 0.5m).ToArray());

        var forecast = new MlNetPriceForecaster().Forecast(coin, 14);

        Assert.IsNotNull(forecast);
        Assert.AreEqual(14, forecast.Points.Count);
        Assert.AreEqual(coin.Latest!.Date, forecast.LastObservedDate);
        Assert.AreEqual(coin.Latest.Close, forecast.LastClose);
        for (var step = 0; step < forecast.Points.Count; step++)
        {
            Assert.AreEqual(coin.Latest.Date.AddDays(step + 1), forecast.Points[step].Date);
        }
    }

    [TestMethod]
    public void Forecast_BandAlwaysEnclosesTheExpectedValue()
    {
        var coin = Coin(Noisy(150, baseline: 200m, amplitude: 25m));

        var forecast = new MlNetPriceForecaster().Forecast(coin, 30)!;

        foreach (var point in forecast.Points)
        {
            Assert.IsTrue(point.LowerBound <= point.Expected, $"Lower {point.LowerBound} above expected {point.Expected}");
            Assert.IsTrue(point.Expected <= point.UpperBound, $"Expected {point.Expected} above upper {point.UpperBound}");
            Assert.IsTrue(point.Expected > 0, "Forecast prices must be positive for this series");
        }
    }

    [TestMethod]
    public void Forecast_BandWidensWithTheHorizon()
    {
        var coin = Coin(Noisy(150, baseline: 200m, amplitude: 25m));

        var points = new MlNetPriceForecaster().Forecast(coin, 30)!.Points;

        // The band is multiplicative around a moving centre, so its spread is measured in log terms.
        var logWidths = points.Select(p => Math.Log((double)(p.UpperBound / p.LowerBound))).ToList();
        for (var i = 1; i < logWidths.Count; i++)
        {
            Assert.IsTrue(logWidths[i] >= logWidths[i - 1], $"Band narrowed on day {i + 1}");
        }
        Assert.IsTrue(logWidths[^1] > logWidths[0], "The band should be wider at the end of the horizon");
    }

    [TestMethod]
    public void Forecast_OfAFlatSeries_StaysNearTheLastClose()
    {
        var coin = Coin(Enumerable.Repeat(50m, 100).ToArray());

        var forecast = new MlNetPriceForecaster().Forecast(coin, 10)!;

        foreach (var point in forecast.Points)
        {
            Assert.AreEqual(50m, point.Expected, 0.5m);
        }
    }

    [TestMethod]
    public void Forecast_OfAnUpwardTrend_ContinuesUpward()
    {
        var closes = Enumerable.Range(0, 120).Select(i => 100m + i).ToArray();
        var coin = Coin(closes);

        var forecast = new MlNetPriceForecaster().Forecast(coin, 7)!;

        Assert.IsTrue(forecast.Points[0].Expected > closes[^1] - 5m, "The first day should continue the trend");
        Assert.IsTrue(forecast.Points[^1].Expected > forecast.Points[0].Expected, "The trend should keep rising");
    }

    [TestMethod]
    public void Forecast_IsScaledToThePriceLevel_SoTinyAndLargePricesGiveTheSameShape()
    {
        var shape = Noisy(120, baseline: 1m, amplitude: 0.1m);
        var small = Coin(shape.Select(v => v * 0.00002m).ToArray());
        var large = Coin(shape.Select(v => v * 60_000m).ToArray());

        var smallForecast = new MlNetPriceForecaster().Forecast(small, 5)!;
        var largeForecast = new MlNetPriceForecaster().Forecast(large, 5)!;

        for (var step = 0; step < 5; step++)
        {
            var smallRatio = smallForecast.Points[step].Expected / small.Latest!.Close;
            var largeRatio = largeForecast.Points[step].Expected / large.Latest!.Close;
            Assert.AreEqual((double)smallRatio, (double)largeRatio, 0.001);
        }
    }

    [TestMethod]
    public void Forecast_IsDeterministic()
    {
        var coin = Coin(Noisy(120, baseline: 300m, amplitude: 20m));
        var forecaster = new MlNetPriceForecaster();

        var first = forecaster.Forecast(coin, 10)!;
        var second = forecaster.Forecast(coin, 10)!;

        CollectionAssert.AreEqual(first.Points.Select(p => p.Expected).ToList(), second.Points.Select(p => p.Expected).ToList());
    }

    [TestMethod]
    public void Forecast_ReturnsNull_WhenTheHistoryIsShorterThanTheMinimum()
    {
        var coin = Coin(Enumerable.Range(0, ForecastRules.MinHistoryDays - 1).Select(i => 10m + i).ToArray());

        Assert.IsNull(new MlNetPriceForecaster().Forecast(coin, 7));
    }

    [TestMethod]
    public void Forecast_ReturnsNull_WhenTheCoinHasNoCandles()
    {
        var coin = new CoinHistory("XYZUSDT", "Empty", []);

        Assert.IsNull(new MlNetPriceForecaster().Forecast(coin, 7));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(ForecastRules.MaxHorizonDays + 1)]
    public void Forecast_Throws_WhenTheHorizonIsOutOfRange(int horizonDays)
    {
        var coin = Coin(Enumerable.Range(0, 120).Select(i => 10m + i).ToArray());

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MlNetPriceForecaster().Forecast(coin, horizonDays));
    }

    [TestMethod]
    public void Forecast_AndBacktest_OfEveryEmbeddedCoin_AtTheLongestHorizon_StayFinite()
    {
        // The recursive path can diverge for some origins of the real history. It must not overflow the prices.
        var forecaster = new MlNetPriceForecaster();
        var coins = new EmbeddedPriceHistory().Coins;
        Assert.IsTrue(coins.Count > 0);

        foreach (var coin in coins)
        {
            var forecast = forecaster.Forecast(coin, ForecastRules.MaxHorizonDays);
            Assert.IsNotNull(forecast, coin.Symbol);
            Assert.AreEqual(ForecastRules.MaxHorizonDays, forecast.Points.Count);

            var backtest = forecaster.Backtest(coin, ForecastRules.MaxHorizonDays);
            Assert.IsNotNull(backtest, coin.Symbol);
        }
    }

    /// <summary>A coin whose candles run on consecutive days from <see cref="FirstDay"/>, with the given closes.</summary>
    private static CoinHistory Coin(decimal[] closes)
    {
        var candles = closes
            .Select((close, i) => new CoinPrice(FirstDay.AddDays(i), close, close, close, close, 1000m))
            .ToList();
        return new CoinHistory("TESTUSDT", "Test coin", candles);
    }

    /// <summary>A deterministic wavy series around a baseline, so tests do not depend on random numbers.</summary>
    private static decimal[] Noisy(int count, decimal baseline, decimal amplitude) =>
        Enumerable.Range(0, count)
            .Select(i => baseline + amplitude * (decimal)Math.Sin(i * 0.7) + amplitude * 0.3m * (decimal)Math.Cos(i * 0.23))
            .ToArray();
}
