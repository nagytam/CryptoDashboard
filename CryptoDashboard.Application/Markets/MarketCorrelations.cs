using CryptoDashboard.Application.Economy;

namespace CryptoDashboard.Application.Markets;

/// <summary>
/// Monthly changes of prices and yields, for comparing how a coin and the traditional assets move together.
/// Each change is set against the month before, and only when that month exists. Kept free of UI code so it can be tested directly.
/// </summary>
public static class MarketCorrelations
{
    /// <summary>The percentage change of the last value of each month against the month before, dated by the later month.</summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> MonthlyPercentChanges(IReadOnlyList<(DateOnly Date, decimal Value)> points)
    {
        var lastOfMonth = GrowthStatistics.LastOfMonth(points);
        var byMonth = lastOfMonth.ToDictionary(point => point.Date, point => point.Value);
        var result = new List<(DateOnly Date, decimal Value)>();
        foreach (var (date, value) in lastOfMonth)
        {
            if (byMonth.TryGetValue(date.AddMonths(-1), out var previous) && previous != 0)
            {
                result.Add((date, (value - previous) / previous * 100m));
            }
        }

        return result;
    }

    /// <summary>The change of the last value of each month against the month before, in the units of the series. Used for yields, which are already percentages.</summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> MonthlyDifferences(IReadOnlyList<(DateOnly Date, decimal Value)> points)
    {
        var lastOfMonth = GrowthStatistics.LastOfMonth(points);
        var byMonth = lastOfMonth.ToDictionary(point => point.Date, point => point.Value);
        var result = new List<(DateOnly Date, decimal Value)>();
        foreach (var (date, value) in lastOfMonth)
        {
            if (byMonth.TryGetValue(date.AddMonths(-1), out var previous))
            {
                result.Add((date, value - previous));
            }
        }

        return result;
    }

    /// <summary>
    /// The points of the months that have ended by the given day. The month the day falls in is still open, so its
    /// last value is only a partial-month value and is left out.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> CompletedMonths(IReadOnlyList<(DateOnly Date, decimal Value)> points, DateOnly today)
    {
        var openMonth = new DateOnly(today.Year, today.Month, 1);
        return points.Where(point => point.Date < openMonth).ToList();
    }

    /// <summary>The points dated on or after the start. A null start keeps all of them.</summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> Since(IReadOnlyList<(DateOnly Date, decimal Value)> points, DateOnly? start) =>
        start is null ? points : points.Where(point => point.Date >= start.Value).ToList();
}
