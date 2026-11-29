using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Economy;

/// <summary>Calculations on a money supply series, kept free of UI code so they can be tested directly.</summary>
public static class MoneySupplyStatistics
{
    /// <summary>
    /// The percentage change from the last observation on or before one year before the latest observation, to the
    /// latest observation. Null when the series has no observation that old or the earlier value is zero.
    /// </summary>
    public static decimal? YearOverYearPercent(MoneySupplyHistory history)
    {
        if (history.Latest is not { } latest)
        {
            return null;
        }

        var yearAgo = latest.Date.AddYears(-1);
        var earlier = history.Points.LastOrDefault(point => point.Date <= yearAgo);
        if (earlier is null || earlier.Value == 0)
        {
            return null;
        }

        return (latest.Value - earlier.Value) / earlier.Value * 100m;
    }
}
