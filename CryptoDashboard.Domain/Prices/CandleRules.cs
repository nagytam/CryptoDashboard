namespace CryptoDashboard.Domain.Prices;

/// <summary>Basic checks a daily candle must pass before it is stored or shown.</summary>
public static class CandleRules
{
    /// <summary>The largest allowed close-to-close move of one day, as a fraction (0.5 = 50 %).</summary>
    public const decimal MaxDailyMove = 0.5m;

    /// <summary>Returns why the candle breaks a rule, or null when it passes.</summary>
    public static string? Problem(decimal open, decimal high, decimal low, decimal close, decimal volume)
    {
        if (open <= 0 || high <= 0 || low <= 0 || close <= 0)
        {
            return "a price is not positive";
        }

        if (volume < 0)
        {
            return "the volume is negative";
        }

        if (low > high)
        {
            return "the low is above the high";
        }

        if (open < low || open > high)
        {
            return "the open is outside the low-to-high range";
        }

        if (close < low || close > high)
        {
            return "the close is outside the low-to-high range";
        }

        return null;
    }

    /// <summary>
    /// The days with no candle between the first and the last date, as inclusive ranges. Indicators count candles by
    /// position, so a missing day is silently read as the day before it. Duplicates are ignored.
    /// </summary>
    public static IReadOnlyList<(DateOnly From, DateOnly To)> MissingRanges(IEnumerable<DateOnly> dates)
    {
        var sorted = dates.Distinct().OrderBy(d => d).ToList();
        var ranges = new List<(DateOnly From, DateOnly To)>();
        for (var i = 1; i < sorted.Count; i++)
        {
            var gap = sorted[i].DayNumber - sorted[i - 1].DayNumber - 1;
            if (gap > 0)
            {
                ranges.Add((sorted[i - 1].AddDays(1), sorted[i].AddDays(-1)));
            }
        }

        return ranges;
    }

    /// <summary>True when the close moved by more than <see cref="MaxDailyMove"/> against the previous close.</summary>
    public static bool IsLargeMove(decimal previousClose, decimal close) =>
        previousClose > 0 && Math.Abs(close / previousClose - 1m) > MaxDailyMove;
}
