namespace CryptoDashboard.Application.Economy;

/// <summary>
/// The Pearson correlation of two economic series, and how many dates they share.
/// </summary>
/// <param name="Coefficient">Between -1 and 1, or null when it cannot be calculated.</param>
/// <param name="Observations">The number of dates both series have a value for.</param>
public sealed record Correlation(decimal? Coefficient, int Observations);

/// <summary>Correlations between economic series, kept free of UI code so they can be tested directly.</summary>
public static class CorrelationStatistics
{
    /// <summary>The fewest shared dates from which a correlation is reported.</summary>
    public const int MinObservations = 3;

    /// <summary>
    /// The correlation of the two series over the dates they both have a value for. Null when there are fewer than
    /// <see cref="MinObservations"/> shared dates, or when either series does not change over them.
    /// </summary>
    public static Correlation Between(IReadOnlyList<(DateOnly Date, decimal Value)> first, IReadOnlyList<(DateOnly Date, decimal Value)> second) =>
        Between(first, second.ToDictionary(point => point.Date, point => point.Value));

    /// <summary>
    /// The same as <see cref="Between(IReadOnlyList{ValueTuple{DateOnly, decimal}}, IReadOnlyList{ValueTuple{DateOnly, decimal}})"/>, with the second series
    /// already indexed by date. A matrix of many pairs builds each index once instead of once per pair.
    /// </summary>
    public static Correlation Between(IReadOnlyList<(DateOnly Date, decimal Value)> first, IReadOnlyDictionary<DateOnly, decimal> secondByDate)
    {
        var pairs = first
            .Where(point => secondByDate.ContainsKey(point.Date))
            .Select(point => ((double)point.Value, (double)secondByDate[point.Date]))
            .ToList();

        return new Correlation(Pearson(pairs), pairs.Count);
    }

    private static decimal? Pearson(IReadOnlyList<(double X, double Y)> pairs)
    {
        if (pairs.Count < MinObservations)
        {
            return null;
        }

        var meanX = pairs.Average(pair => pair.X);
        var meanY = pairs.Average(pair => pair.Y);
        double covariance = 0, varianceX = 0, varianceY = 0;
        foreach (var (x, y) in pairs)
        {
            covariance += (x - meanX) * (y - meanY);
            varianceX += (x - meanX) * (x - meanX);
            varianceY += (y - meanY) * (y - meanY);
        }

        if (varianceX == 0 || varianceY == 0)
        {
            return null;
        }

        // Rounding can push the result a hair outside [-1, 1].
        return (decimal)Math.Clamp(covariance / Math.Sqrt(varianceX * varianceY), -1, 1);
    }
}
