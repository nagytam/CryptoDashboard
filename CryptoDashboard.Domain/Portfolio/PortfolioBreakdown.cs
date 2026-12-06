namespace CryptoDashboard.Domain.Portfolio;

/// <summary>
/// One group of a breakdown: the value of its holdings, how many holdings it covers, and its share of the total
/// value, from 0 to 1.
/// </summary>
public sealed record PortfolioSlice<TKey>(TKey Key, decimal Value, int Count, decimal Share);

public static class PortfolioBreakdown
{
    /// <summary>The institute key of a holding with no institute, so every holding falls in some group.</summary>
    public const string NoInstitute = "";

    /// <summary>
    /// Sums the value of the priced holdings by the key <paramref name="keyOf"/> gives each holding. A holding with no
    /// price, or a value of zero, is left out: it adds nothing to a chart. The groups are sorted by value, largest
    /// first; groups of equal value keep the order they first appear in.
    /// </summary>
    public static IReadOnlyList<PortfolioSlice<TKey>> By<TKey>(IEnumerable<HoldingLine> lines, Func<Holding, TKey> keyOf)
        where TKey : notnull
    {
        var groups = lines
            .Where(line => line.Status == HoldingStatus.Priced && line.Value is > 0m)
            .GroupBy(line => keyOf(line.Holding))
            .Select(group => (Key: group.Key, Value: group.Sum(line => line.Value!.Value), Count: group.Count()))
            .ToList();

        var total = groups.Sum(group => group.Value);
        return groups
            .OrderByDescending(group => group.Value)
            .Select(group => new PortfolioSlice<TKey>(group.Key, group.Value, group.Count, group.Value / total))
            .ToList();
    }

    /// <summary>The value by institute. A holding with no institute, or a blank one, is grouped under <see cref="NoInstitute"/>.</summary>
    public static IReadOnlyList<PortfolioSlice<string>> ByInstitute(IEnumerable<HoldingLine> lines) =>
        By(lines, holding => string.IsNullOrWhiteSpace(holding.Institute) ? NoInstitute : holding.Institute.Trim());

    /// <summary>The value by investment type: coins, stocks and funds.</summary>
    public static IReadOnlyList<PortfolioSlice<HoldingKind>> ByKind(IEnumerable<HoldingLine> lines) =>
        By(lines, holding => holding.Kind);
}
