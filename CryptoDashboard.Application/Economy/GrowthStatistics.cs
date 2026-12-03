namespace CryptoDashboard.Application.Economy;

/// <summary>Year-over-year changes of any economic series, kept free of UI code so they can be tested directly.</summary>
public static class GrowthStatistics
{
    /// <summary>
    /// The last value of each calendar month, dated on the first day of that month, so that a daily series lines up
    /// with monthly ones.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> LastOfMonth(IEnumerable<(DateOnly Date, decimal Value)> points) =>
        points
            .GroupBy(point => new DateOnly(point.Date.Year, point.Date.Month, 1))
            .OrderBy(group => group.Key)
            .Select(group => (group.Key, group.MaxBy(point => point.Date)!.Value))
            .ToList();

    /// <summary>
    /// The percentage change against the observation exactly one year earlier, for every observation that has one.
    /// Observations without a comparable earlier value, or with a zero earlier value, are left out.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> YearOverYearPercent(IReadOnlyList<(DateOnly Date, decimal Value)> points)
    {
        var byDate = points.ToDictionary(point => point.Date, point => point.Value);
        var result = new List<(DateOnly Date, decimal Value)>();
        foreach (var (date, value) in points)
        {
            if (byDate.TryGetValue(date.AddYears(-1), out var earlier) && earlier != 0)
            {
                result.Add((date, (value - earlier) / earlier * 100m));
            }
        }

        return result;
    }

    /// <summary>
    /// The change against the observation exactly one year earlier, in the units of the series. A yield, already a
    /// percentage, changes by percentage points, so it is a difference rather than a percentage change.
    /// Observations without a comparable earlier value are left out.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> YearOverYearChange(IReadOnlyList<(DateOnly Date, decimal Value)> points)
    {
        var byDate = points.ToDictionary(point => point.Date, point => point.Value);
        var result = new List<(DateOnly Date, decimal Value)>();
        foreach (var (date, value) in points)
        {
            if (byDate.TryGetValue(date.AddYears(-1), out var earlier))
            {
                result.Add((date, value - earlier));
            }
        }

        return result;
    }
}
