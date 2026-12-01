namespace CryptoDashboard.Application.Economy;

/// <summary>Year-over-year changes of any economic series, kept free of UI code so they can be tested directly.</summary>
public static class GrowthStatistics
{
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
}
