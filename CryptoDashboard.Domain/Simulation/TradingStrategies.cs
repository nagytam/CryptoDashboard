using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Simulation;

/// <summary>
/// A trading rule. It decides, for every daily close, whether the portfolio should hold the coin.
/// The simulator acts on that decision at the next day's opening price.
/// </summary>
public interface ITradingStrategy
{
    string Name { get; }

    /// <summary>
    /// One entry per candle (same order as <paramref name="candles"/>): true when the strategy
    /// wants to be invested at that day's close. Each entry uses only candles up to and including its day.
    /// </summary>
    IReadOnlyList<bool> DesiredPositions(IReadOnlyList<CoinPrice> candles);
}

/// <summary>Invested from the start and never sells. Used as the benchmark for the other strategies.</summary>
public sealed class BuyAndHoldStrategy : ITradingStrategy
{
    public string Name => "Buy and hold";

    public IReadOnlyList<bool> DesiredPositions(IReadOnlyList<CoinPrice> candles) =>
        Enumerable.Repeat(true, candles.Count).ToArray();
}

/// <summary>
/// Trend following. Holds the coin while the fast simple moving average is above the slow one
/// (a "golden cross" buys, a "death cross" sells).
/// </summary>
public sealed class SmaCrossoverStrategy : ITradingStrategy
{
    public SmaCrossoverStrategy(int fastPeriod, int slowPeriod)
    {
        if (fastPeriod < 1)
        {
            throw new ArgumentException("The fast moving average needs at least 1 day.");
        }

        if (slowPeriod <= fastPeriod)
        {
            throw new ArgumentException("The slow moving average must be longer than the fast one.");
        }

        FastPeriod = fastPeriod;
        SlowPeriod = slowPeriod;
    }

    public int FastPeriod { get; }

    public int SlowPeriod { get; }

    public string Name => $"SMA crossover ({FastPeriod}/{SlowPeriod})";

    public IReadOnlyList<bool> DesiredPositions(IReadOnlyList<CoinPrice> candles)
    {
        var closes = candles.Select(c => (double)c.Close).ToArray();
        var fast = Indicators.Sma(closes, FastPeriod);
        var slow = Indicators.Sma(closes, SlowPeriod);

        var desired = new bool[closes.Length];
        for (var i = 0; i < closes.Length; i++)
        {
            desired[i] = !double.IsNaN(fast[i]) && !double.IsNaN(slow[i]) && fast[i] > slow[i];
        }
        return desired;
    }
}

/// <summary>
/// Mean reversion. Buys when the RSI falls below the oversold level and sells when it rises above
/// the overbought level. Between those levels the previous position is kept.
/// </summary>
public sealed class RsiMeanReversionStrategy : ITradingStrategy
{
    public RsiMeanReversionStrategy(int period, decimal oversold, decimal overbought)
    {
        if (period < 2)
        {
            throw new ArgumentException("The RSI period needs at least 2 days.");
        }

        if (oversold <= 0 || overbought >= 100 || oversold >= overbought)
        {
            throw new ArgumentException("The RSI levels must satisfy 0 < oversold < overbought < 100.");
        }

        Period = period;
        Oversold = oversold;
        Overbought = overbought;
    }

    public int Period { get; }

    public decimal Oversold { get; }

    public decimal Overbought { get; }

    public string Name => $"RSI mean reversion ({Period}, {Oversold:0}/{Overbought:0})";

    public IReadOnlyList<bool> DesiredPositions(IReadOnlyList<CoinPrice> candles)
    {
        var closes = candles.Select(c => (double)c.Close).ToArray();
        var rsi = Indicators.Rsi(closes, Period);
        var oversold = (double)Oversold;
        var overbought = (double)Overbought;

        var desired = new bool[closes.Length];
        var holding = false;
        for (var i = 0; i < closes.Length; i++)
        {
            if (!double.IsNaN(rsi[i]))
            {
                if (rsi[i] < oversold)
                {
                    holding = true;
                }
                else if (rsi[i] > overbought)
                {
                    holding = false;
                }
            }
            desired[i] = holding;
        }
        return desired;
    }
}

/// <summary>Indicator calculations. Values before enough history is available are <see cref="double.NaN"/>.</summary>
public static class Indicators
{
    public static double[] Sma(double[] values, int period)
    {
        var result = new double[values.Length];
        double sum = 0;
        for (var i = 0; i < values.Length; i++)
        {
            sum += values[i];
            if (i >= period)
            {
                sum -= values[i - period];
            }
            result[i] = i >= period - 1 ? sum / period : double.NaN;
        }
        return result;
    }

    /// <summary>Relative strength index with Wilder's smoothing.</summary>
    public static double[] Rsi(double[] closes, int period)
    {
        var result = Enumerable.Repeat(double.NaN, closes.Length).ToArray();
        if (closes.Length <= period)
        {
            return result;
        }

        double averageGain = 0;
        double averageLoss = 0;
        for (var i = 1; i <= period; i++)
        {
            var change = closes[i] - closes[i - 1];
            averageGain += Math.Max(change, 0);
            averageLoss += Math.Max(-change, 0);
        }
        averageGain /= period;
        averageLoss /= period;
        result[period] = RsiValue(averageGain, averageLoss);

        for (var i = period + 1; i < closes.Length; i++)
        {
            var change = closes[i] - closes[i - 1];
            averageGain = (averageGain * (period - 1) + Math.Max(change, 0)) / period;
            averageLoss = (averageLoss * (period - 1) + Math.Max(-change, 0)) / period;
            result[i] = RsiValue(averageGain, averageLoss);
        }
        return result;
    }

    private static double RsiValue(double averageGain, double averageLoss)
    {
        if (averageLoss == 0)
        {
            return averageGain == 0 ? 50 : 100;
        }
        return 100 - 100 / (1 + averageGain / averageLoss);
    }
}
