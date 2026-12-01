using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Economy;

/// <summary>Calculations on a consumer price index series, kept free of UI code so they can be tested directly.</summary>
public static class InflationStatistics
{
    /// <summary>
    /// The inflation rate of every observation that has an observation exactly one year earlier: the percentage change
    /// of the index over that year. Observations without a comparable earlier value, or with a zero earlier value, are left out.
    /// </summary>
    public static IReadOnlyList<ConsumerPricePoint> YearOverYearPercent(ConsumerPriceHistory history)
    {
        var byDate = history.Points.ToDictionary(point => point.Date);
        var result = new List<ConsumerPricePoint>();
        foreach (var point in history.Points)
        {
            if (byDate.TryGetValue(point.Date.AddYears(-1), out var earlier) && earlier.Value != 0)
            {
                result.Add(new ConsumerPricePoint(point.Date, (point.Value - earlier.Value) / earlier.Value * 100m));
            }
        }

        return result;
    }
}
