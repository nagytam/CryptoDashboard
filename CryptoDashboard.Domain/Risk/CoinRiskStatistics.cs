using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Risk;

/// <summary>
/// The risk and return of one coin over a window of its daily history. Percentages are in percent.
/// <see cref="MaxDrawdownPercent"/> is zero or negative: the largest fall from an earlier peak to a later low.
/// <see cref="SharpeRatio"/> is the annualised return above the risk-free rate, divided by the annualised volatility.
/// Every value that needs at least <see cref="RiskMeasures.MinCandles"/> candles, or a risk-free rate, is null otherwise.
/// </summary>
public sealed record CoinRiskStatistics(
    string Symbol,
    DateOnly From,
    DateOnly To,
    int Days,
    decimal? TotalReturnPercent,
    decimal? AnnualisedVolatilityPercent,
    decimal? MaxDrawdownPercent,
    decimal? SharpeRatio);

public static class RiskMeasures
{
    /// <summary>Crypto trades every day, so the annualising factor is 365 days.</summary>
    public const int DaysPerYear = 365;

    /// <summary>The fewest candles from which the statistics are computed.</summary>
    public const int MinCandles = 30;

    /// <summary>
    /// The statistics of a coin over its last <paramref name="windowDays"/> candles, or over all of its candles when
    /// that is null. <paramref name="riskFreePercent"/> is the annual risk-free rate in percent, or null when unknown,
    /// which leaves the Sharpe ratio out.
    /// </summary>
    public static CoinRiskStatistics For(CoinHistory coin, int? windowDays, decimal? riskFreePercent)
    {
        ArgumentNullException.ThrowIfNull(coin);

        var candles = Window(coin.Candles, windowDays);
        if (candles.Count == 0)
        {
            return new CoinRiskStatistics(coin.Symbol, default, default, 0, null, null, null, null);
        }

        var from = candles[0].Date;
        var to = candles[^1].Date;
        var days = candles.Count;
        if (days < MinCandles)
        {
            return new CoinRiskStatistics(coin.Symbol, from, to, days, null, null, null, null);
        }

        var closes = candles.Select(candle => candle.Close).ToList();
        var returns = DailyReturns(candles).Select(daily => daily.Return).ToList();

        var totalReturn = closes[0] == 0 ? (decimal?)null : (closes[^1] - closes[0]) / closes[0] * 100m;
        var volatility = AnnualisedVolatility(returns);
        var sharpe = volatility is { } vol && vol > 0 && riskFreePercent is { } riskFree
            ? (AnnualisedMeanReturn(returns) - riskFree) / vol
            : (decimal?)null;

        return new CoinRiskStatistics(coin.Symbol, from, to, days, totalReturn, volatility, MaxDrawdown(closes), sharpe);
    }

    /// <summary>The last <paramref name="windowDays"/> candles, or all of them when that is null or not positive.</summary>
    public static IReadOnlyList<CoinPrice> Window(IReadOnlyList<CoinPrice> candles, int? windowDays) =>
        windowDays is { } window && window > 0 && candles.Count > window
            ? candles.Skip(candles.Count - window).ToList()
            : candles;

    /// <summary>
    /// The simple daily return of each candle against the candle before it, as a fraction (0.05 is 5%), for the days
    /// after the first. A day after a zero close is left out, since its return is not defined.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Return)> DailyReturns(IReadOnlyList<CoinPrice> candles)
    {
        var result = new List<(DateOnly Date, decimal Return)>();
        for (var i = 1; i < candles.Count; i++)
        {
            var previous = candles[i - 1].Close;
            if (previous != 0)
            {
                result.Add((candles[i].Date, (candles[i].Close - previous) / previous));
            }
        }

        return result;
    }

    /// <summary>The sample standard deviation of the daily returns, scaled to a year, in percent. Null with fewer than two returns.</summary>
    internal static decimal? AnnualisedVolatility(IReadOnlyList<decimal> returns)
    {
        if (returns.Count < 2)
        {
            return null;
        }

        var mean = returns.Average(value => (double)value);
        var variance = returns.Sum(value => Math.Pow((double)value - mean, 2)) / (returns.Count - 1);
        // Rounded to eight decimals: a flat series has no volatility, and floating-point noise must not look like some.
        return Math.Round((decimal)(Math.Sqrt(variance) * Math.Sqrt(DaysPerYear) * 100d), 8);
    }

    /// <summary>The average daily return, scaled to a year (arithmetic), in percent.</summary>
    internal static decimal AnnualisedMeanReturn(IReadOnlyList<decimal> returns) =>
        returns.Average(value => value) * DaysPerYear * 100m;

    /// <summary>The largest fall from a peak to a later low, in percent, zero or negative.</summary>
    internal static decimal MaxDrawdown(IReadOnlyList<decimal> closes)
    {
        var peak = closes[0];
        var worst = 0m;
        foreach (var close in closes)
        {
            if (close > peak)
            {
                peak = close;
            }

            if (peak > 0)
            {
                worst = Math.Min(worst, (close - peak) / peak);
            }
        }

        return worst * 100m;
    }
}
