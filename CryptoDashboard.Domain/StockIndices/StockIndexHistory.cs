namespace CryptoDashboard.Domain.StockIndices;

/// <summary>A daily close of an index, in the index's currency.</summary>
public sealed record StockIndexCandle(DateOnly Date, decimal Close);

/// <summary>The period a change of a stock index is measured over, counted back from the latest close.</summary>
public enum StockIndexTimeframe
{
    Day,
    Week,
    Month,
    Quarter,
    Year,
    FiveYears,
    All,
}

/// <summary>The change of an index over a timeframe.</summary>
public static class StockIndexChange
{
    /// <summary>
    /// The change in percent of the latest close against the close at the start of the timeframe. The start is the last
    /// candle on or before the latest date minus the timeframe, so a day compares with the previous candle, and
    /// <see cref="StockIndexTimeframe.All"/> compares with the first candle. Null when there are fewer than two candles, or
    /// when the history does not reach back to the start of the timeframe.
    /// </summary>
    /// <param name="candles">The daily closes, oldest first.</param>
    public static decimal? ChangePercent(IReadOnlyList<StockIndexCandle> candles, StockIndexTimeframe timeframe)
    {
        if (candles.Count < 2)
        {
            return null;
        }

        var latest = candles[^1];
        var start = timeframe == StockIndexTimeframe.All
            ? candles[0]
            : LastOnOrBefore(candles, Cutoff(latest.Date, timeframe));

        if (start is null || start.Date == latest.Date || start.Close <= 0m)
        {
            return null;
        }

        return (latest.Close - start.Close) / start.Close * 100m;
    }

    /// <summary>The last day that counts as the start of a timeframe that ends on <paramref name="latest"/>.</summary>
    private static DateOnly Cutoff(DateOnly latest, StockIndexTimeframe timeframe) => timeframe switch
    {
        StockIndexTimeframe.Day => latest.AddDays(-1),
        StockIndexTimeframe.Week => latest.AddDays(-7),
        StockIndexTimeframe.Month => latest.AddMonths(-1),
        StockIndexTimeframe.Quarter => latest.AddMonths(-3),
        StockIndexTimeframe.Year => latest.AddYears(-1),
        StockIndexTimeframe.FiveYears => latest.AddYears(-5),
        _ => throw new ArgumentOutOfRangeException(nameof(timeframe), timeframe, null),
    };

    private static StockIndexCandle? LastOnOrBefore(IReadOnlyList<StockIndexCandle> candles, DateOnly cutoff)
    {
        for (var i = candles.Count - 1; i >= 0; i--)
        {
            if (candles[i].Date <= cutoff)
            {
                return candles[i];
            }
        }

        return null;
    }
}
