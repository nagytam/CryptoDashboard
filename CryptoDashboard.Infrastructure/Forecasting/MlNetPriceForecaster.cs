using System.Diagnostics.CodeAnalysis;
using CryptoDashboard.Application.Forecasting;
using CryptoDashboard.Domain.Forecasting;
using CryptoDashboard.Domain.Prices;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace CryptoDashboard.Infrastructure.Forecasting;

/// <summary>
/// Adapter for <see cref="IPriceForecaster"/> built on ML.NET.
/// </summary>
/// <remarks>
/// <para>
/// The model is a linear regression trained with ML.NET's SDCA trainer that learns the next day's log return from the previous
/// <see cref="LagCount"/> log returns of the same coin. Returns are measured in percent so that the fit works
/// on values of order 1. It forecasts one day at a time, feeding each predicted
/// return back in, so the forecast is a recursive path.
/// </para>
/// <para>
/// The 95% band is not learned. It is the recent realized volatility (the standard deviation of the last
/// <see cref="VolatilityDays"/> log returns) scaled by the square root of the horizon, which is how uncertainty
/// of a random-walk-like price grows with time.
/// </para>
/// <para>
/// Only managed ML.NET trainers are used. ML.NET's time-series trainers depend on native libraries, and FastTree
/// reads process statistics, which WebAssembly does not support. Both fail in a browser. Training is deterministic and uses no background threads.
/// </para>
/// </remarks>
public sealed class MlNetPriceForecaster : IPriceForecaster
{
    /// <summary>How many previous daily log returns the model sees when it predicts the next one.</summary>
    private const int LagCount = 10;

    /// <summary>How many of the latest days the model trains on. Limits the training time, which WebAssembly
    /// (a single thread, running the code interpreted) makes much longer than .NET.</summary>
    private const int TrainingDays = 365;

    /// <summary>The cap on SDCA's passes over the training rows.</summary>
    private const int MaxIterations = 100;

    /// <summary>The window of recent log returns that sets the width of the band.</summary>
    private const int VolatilityDays = 30;

    /// <summary>Standard-normal quantile for a two-sided 95% band.</summary>
    private const double Z95 = 1.96;

    private const int Seed = 1;

    /// <summary>Log returns are multiplied by this before training, and the prediction divided by it again.</summary>
    private const double PercentScale = 100d;

    /// <summary>
    /// The largest daily return, in percent, that a step of the recursive path may take. The linear model is not
    /// constrained to be stable when its own predictions are fed back in, so for some origins the path diverges
    /// (daily predictions of tens of percent). Unbounded, that overflows the decimal prices. A day above this is not
    /// a realistic forecast, so each predicted return is clamped to it.
    /// </summary>
    private const double MaxDailyReturn = 10d;

    
    public PriceForecast? Forecast(CoinHistory coin, int horizonDays)
    {
        if (!ForecastRules.IsValidHorizon(horizonDays))
        {
            throw new ArgumentOutOfRangeException(nameof(horizonDays), horizonDays,
                $"The horizon must be between {ForecastRules.MinHorizonDays} and {ForecastRules.MaxHorizonDays} days.");
        }

        var latest = coin.Latest;
        if (latest is null || coin.Candles.Count < ForecastRules.MinHistoryDays)
        {
            return null;
        }

        var closes = coin.Candles.Select(candle => (double)candle.Close).ToArray();
        if (closes.Any(close => close <= 0))
        {
            return null;
        }

        var returns = LogReturns(closes);
        var recentReturns = returns.Length > TrainingDays ? returns[^TrainingDays..] : returns;
        var rows = LagRows(recentReturns);
        if (rows.Count == 0)
        {
            return null;
        }

        var engine = Train(rows);
        var volatility = StandardDeviation(returns.TakeLast(VolatilityDays));

        var path = Project(engine, returns, (double)latest.Close, volatility, horizonDays);
        if (path is null)
        {
            return null;
        }

        var points = new ForecastPoint[horizonDays];
        for (var step = 1; step <= horizonDays; step++)
        {
            var (expected, lower, upper) = path[step - 1];
            points[step - 1] = new ForecastPoint(latest.Date.AddDays(step), expected, lower, upper);
        }

        return new PriceForecast(coin.Symbol, coin.Name, latest.Date, latest.Close, points);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The model is trained once, on the returns before the first forecast was made, and each forecast then uses only
    /// the days up to its own origin. So no forecast sees a later day. The model is not retrained along the test window.
    /// </remarks>
    public ForecastBacktest? Backtest(CoinHistory coin, int horizonDays)
    {
        if (!ForecastRules.IsValidHorizon(horizonDays))
        {
            throw new ArgumentOutOfRangeException(nameof(horizonDays), horizonDays,
                $"The horizon must be between {ForecastRules.MinHorizonDays} and {ForecastRules.MaxHorizonDays} days.");
        }

        var testDays = ForecastRules.BacktestDays;
        var candles = coin.Candles;
        var count = candles.Count;

        // The first origin leaves the training days before it, and the last target is the latest candle.
        var firstOrigin = count - testDays - horizonDays;
        if (firstOrigin < ForecastRules.MinHistoryDays)
        {
            return null;
        }

        var closes = candles.Select(candle => (double)candle.Close).ToArray();
        if (closes.Any(close => close <= 0))
        {
            return null;
        }

        var returns = LogReturns(closes);
        var trainingReturns = returns[..firstOrigin];
        var recentReturns = trainingReturns.Length > TrainingDays ? trainingReturns[^TrainingDays..] : trainingReturns;
        var rows = LagRows(recentReturns);
        if (rows.Count == 0)
        {
            return null;
        }

        var engine = Train(rows);

        var modelError = 0m;
        var noChangeError = 0m;
        var inside = 0;
        for (var origin = firstOrigin; origin < count - horizonDays; origin++)
        {
            var volatility = StandardDeviation(returns[..origin].TakeLast(VolatilityDays));
            var path = Project(engine, returns[..origin], closes[origin], volatility, horizonDays);
            if (path is null)
            {
                return null;
            }

            var target = origin + horizonDays;
            var actual = candles[target].Close;
            var (expected, lower, upper) = path[horizonDays - 1];
            modelError += Math.Abs(expected - actual) / actual;
            noChangeError += Math.Abs(candles[origin].Close - actual) / actual;
            if (actual >= lower && actual <= upper)
            {
                inside++;
            }
        }

        return new ForecastBacktest(
            horizonDays,
            testDays,
            candles[count - testDays].Date,
            candles[count - 1].Date,
            modelError / testDays * 100m,
            noChangeError / testDays * 100m,
            inside * 100m / testDays);
    }

    /// <summary>
    /// Projects the next <paramref name="horizonDays"/> closes from the returns up to the origin, one day at a time:
    /// the expected close and the band for each day. Null when the model gives no finite prediction.
    /// </summary>
    private static (decimal Expected, decimal Lower, decimal Upper)[]? Project(
        PredictionEngine<LagFeatures, RegressionOutput> engine,
        double[] returns,
        double originClose,
        double volatility,
        int horizonDays)
    {
        var recent = returns.TakeLast(LagCount).ToList();
        var cumulativeReturn = 0d;
        var path = new (decimal Expected, decimal Lower, decimal Upper)[horizonDays];
        for (var step = 1; step <= horizonDays; step++)
        {
            var predicted = Predict(engine, recent);
            if (!double.IsFinite(predicted))
            {
                return null;
            }

            predicted = Math.Clamp(predicted, -MaxDailyReturn, MaxDailyReturn);
            recent.Add(predicted);
            recent.RemoveAt(0);
            cumulativeReturn += predicted / PercentScale;

            var center = originClose * Math.Exp(cumulativeReturn);
            var band = Z95 * volatility / PercentScale * Math.Sqrt(step);
            var expected = (decimal)center;
            var lower = (decimal)(center * Math.Exp(-band));
            var upper = (decimal)(center * Math.Exp(band));

            path[step - 1] = (expected, Math.Min(lower, expected), Math.Max(upper, expected));
        }

        return path;
    }

    /// <summary>Log returns between consecutive closes, oldest first.</summary>
    private static double[] LogReturns(double[] closes)
    {
        var returns = new double[closes.Length - 1];
        for (var i = 1; i < closes.Length; i++)
        {
            returns[i - 1] = Math.Log(closes[i] / closes[i - 1]) * PercentScale;
        }

        return returns;
    }

    /// <summary>One training row per day: the <see cref="LagCount"/> returns before it, and the return itself.</summary>
    private static List<LagRow> LagRows(double[] returns)
    {
        var rows = new List<LagRow>();
        for (var i = LagCount; i < returns.Length; i++)
        {
            var lags = new float[LagCount];
            for (var lag = 0; lag < LagCount; lag++)
            {
                lags[lag] = (float)returns[i - LagCount + lag];
            }

            rows.Add(new LagRow { Lags = lags, Next = (float)returns[i] });
        }

        return rows;
    }

    /// <summary>Trains a linear SDCA regression on the lag rows and returns a prediction engine for it.</summary>
    private static PredictionEngine<LagFeatures, RegressionOutput> Train(List<LagRow> rows)
    {
        var ml = new MLContext(seed: Seed);
        var data = ml.Data.LoadFromEnumerable(rows);

        // One thread, and no shuffling of the rows: the rows are chronological, and shuffling waits on a background
        // task, which WebAssembly (single-threaded) cannot do. Single-threaded training is also reproducible.
        var pipeline = ml.Regression.Trainers.Sdca(new SdcaRegressionTrainer.Options
        {
            LabelColumnName = nameof(LagRow.Next),
            FeatureColumnName = nameof(LagRow.Lags),
            NumberOfThreads = 1,
            Shuffle = false,
            MaximumNumberOfIterations = MaxIterations,
        });

        var model = pipeline.Fit(data);
        return ml.Model.CreatePredictionEngine<LagFeatures, RegressionOutput>(model);
    }

    /// <summary>The predicted next log return in percent, given the most recent returns (oldest first).</summary>
    private static double Predict(PredictionEngine<LagFeatures, RegressionOutput> engine, IReadOnlyList<double> recent)
    {
        var lags = new float[LagCount];
        for (var lag = 0; lag < LagCount; lag++)
        {
            lags[lag] = (float)recent[lag];
        }

        return engine.Predict(new LagFeatures { Lags = lags }).Score;
    }

    private static double StandardDeviation(IEnumerable<double> values)
    {
        var list = values.ToList();
        if (list.Count < 2)
        {
            return 0;
        }

        var mean = list.Average();
        return Math.Sqrt(list.Sum(value => (value - mean) * (value - mean)) / (list.Count - 1));
    }

    /// <summary>A training row: the lagged returns and the return that followed them.</summary>
    private sealed class LagRow
    {
        [VectorType(LagCount)]
        public float[] Lags { get; set; } = [];

        public float Next { get; set; }
    }

    /// <summary>The features of one prediction.</summary>
    private sealed class LagFeatures
    {
        [VectorType(LagCount)]
        public float[] Lags { get; set; } = [];
    }

    /// <summary>The model output: the predicted next log return.</summary>
    private sealed class RegressionOutput
    {
        [SuppressMessage("Major Code Smell", "S1144", Justification = "ML.NET sets the property by reflection.")]
        public float Score { get; set; }
    }
}
