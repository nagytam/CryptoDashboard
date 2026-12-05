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

    /// <summary>The share of the day's total dollar volume that a fund traded, in percent, or null when the fund or the total has no row that day.</summary>
    public static decimal? ShareOfTotal(IReadOnlyList<SpotBitcoinEtfDay> rows, string ticker, DateOnly date)
    {
        var total = rows.Where(row => row.Date == date).Sum(row => row.DollarVolume);
        var fund = rows.FirstOrDefault(row => row.Date == date && row.Ticker == ticker);
        return fund is null || total <= 0m ? null : fund.DollarVolume / total * 100m;
    }

    /// <summary>The average dollar volume of a fund over its last rows, at most the given number of days. Null when the fund has no rows.</summary>
    public static decimal? AverageDollarVolume(IReadOnlyList<SpotBitcoinEtfDay> fundRows, int days)
    {
        if (fundRows.Count == 0 || days < 1)
        {
            return null;
        }

        return fundRows.Skip(Math.Max(0, fundRows.Count - days)).Average(row => row.DollarVolume);
    }
}
