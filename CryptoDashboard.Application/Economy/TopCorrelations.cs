namespace CryptoDashboard.Application.Economy;

/// <summary>A named series of dated values, such as the daily changes of one company.</summary>
public sealed record NamedSeries(string Name, IReadOnlyList<(DateOnly Date, decimal Value)> Points);

/// <summary>Two named series and their correlation over the dates they share.</summary>
public sealed record CorrelatedPair(string First, string Second, decimal Coefficient, int Observations);

/// <summary>The strongest positive and the strongest negative correlations among a set of series.</summary>
/// <param name="Positive">Largest coefficient first. Empty when no pair correlates positively.</param>
/// <param name="Negative">Most negative coefficient first. Empty when no pair correlates negatively.</param>
public sealed record CorrelationLeaders(IReadOnlyList<CorrelatedPair> Positive, IReadOnlyList<CorrelatedPair> Negative);

/// <summary>Finds the strongest correlations among every pair of a set of series.</summary>
public static class TopCorrelations
{
    /// <summary>
    /// Correlates every pair of series and returns the <paramref name="count"/> strongest positive and negative pairs.
    /// Pairs without a coefficient (too few shared dates, or a series that does not change) are left out, and a
    /// coefficient of exactly zero is neither positive nor negative.
    /// </summary>
    public static CorrelationLeaders Rank(IReadOnlyList<NamedSeries> series, int count)
    {
        var pairs = new List<CorrelatedPair>();
        for (var first = 0; first < series.Count; first++)
        {
            for (var second = first + 1; second < series.Count; second++)
            {
                var correlation = CorrelationStatistics.Between(series[first].Points, series[second].Points);
                if (correlation.Coefficient is { } coefficient)
                {
                    pairs.Add(new CorrelatedPair(series[first].Name, series[second].Name, coefficient, correlation.Observations));
                }
            }
        }

        return Leaders(pairs, count);
    }

    /// <summary>
    /// The <paramref name="count"/> strongest positive and the <paramref name="count"/> strongest negative pairs of the given pairs,
    /// strongest first. Ties are ordered by name, so the lists do not depend on the order of the pairs.
    /// </summary>
    public static CorrelationLeaders Leaders(IEnumerable<CorrelatedPair> pairs, int count)
    {
        var all = pairs.ToList();
        var positive = all
            .Where(pair => pair.Coefficient > 0)
            .OrderByDescending(pair => pair.Coefficient)
            .ThenBy(pair => pair.First, StringComparer.Ordinal)
            .ThenBy(pair => pair.Second, StringComparer.Ordinal)
            .Take(count)
            .ToList();
        var negative = all
            .Where(pair => pair.Coefficient < 0)
            .OrderBy(pair => pair.Coefficient)
            .ThenBy(pair => pair.First, StringComparer.Ordinal)
            .ThenBy(pair => pair.Second, StringComparer.Ordinal)
            .Take(count)
            .ToList();

        return new CorrelationLeaders(positive, negative);
    }

    /// <summary>
    /// The percentage change from each value to the next, dated by the later value. Values must be in ascending date
    /// order. A step from a zero value has no change and is skipped.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> DailyChanges(IEnumerable<(DateOnly Date, decimal Value)> values)
    {
        var changes = new List<(DateOnly Date, decimal Value)>();
        var hasPrevious = false;
        decimal previous = 0;
        foreach (var (date, value) in values)
        {
            if (hasPrevious && previous != 0)
            {
                changes.Add((date, (value - previous) / previous * 100m));
            }

            previous = value;
            hasPrevious = true;
        }

        return changes;
    }
}
