namespace CryptoDashboard.Domain.Etf;

/// <summary>
/// One spot Bitcoin ETF on one day: its closing price in US dollars and the number of shares traded. The shares traded
/// times the price is the dollar volume. This is trading activity, not the net money that flowed into or out of the fund:
/// the free sources do not publish the shares outstanding that a net flow needs.
/// </summary>
public sealed record SpotBitcoinEtfDay(DateOnly Date, string Ticker, decimal Close, decimal Volume)
{
    /// <summary>The shares traded times the closing price, in US dollars, as an estimate of the day's trading.</summary>
    public decimal DollarVolume => Close * Volume;
}

public static class SpotBitcoinEtfMetrics
{
    /// <summary>The total dollar volume of all funds on each day, oldest first.</summary>
    public static IReadOnlyList<(DateOnly Date, decimal DollarVolume)> TotalDollarVolume(IReadOnlyList<SpotBitcoinEtfDay> rows) =>
        rows.GroupBy(row => row.Date)
            .OrderBy(group => group.Key)
            .Select(group => (group.Key, group.Sum(row => row.DollarVolume)))
            .ToList();

    /// <summary>The percent change of a fund's close from the day before its latest row, or null when that day is missing.</summary>
    public static decimal? DailyChange(IReadOnlyList<SpotBitcoinEtfDay> ticker)
    {
        if (ticker.Count < 2)
        {
            return null;
        }

        var last = ticker[^1];
        var previous = ticker[^2];
        return previous.Close > 0m && last.Date.DayNumber - previous.Date.DayNumber == 1
            ? (last.Close - previous.Close) / previous.Close * 100m
            : null;
    }
}
