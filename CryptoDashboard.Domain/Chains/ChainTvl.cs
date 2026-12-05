namespace CryptoDashboard.Domain.Chains;

/// <summary>The total value locked in the DeFi protocols of one blockchain on one day, in US dollars, from DefiLlama.</summary>
public sealed record ChainTvlDay(DateOnly Date, string Chain, decimal Tvl);

/// <summary>A blockchain in the ranking: its value now, the change over 7 and 30 days, and its share of the total of the ranked chains.</summary>
public sealed record ChainRank(string Chain, decimal Tvl, decimal? Change7d, decimal? Change30d, decimal Share);

public static class ChainTvlRanking
{
    /// <summary>The number of days a comparison day may be off by, to allow for gaps in the history.</summary>
    public const int ComparisonToleranceDays = 3;

    /// <summary>
    /// The chains ranked by their value on the latest day that has any. Changes compare with the last value on or before 7 and 30
    /// days earlier, within <see cref="ComparisonToleranceDays"/>; a chain without one has no change. Chains with no value are left out.
    /// </summary>
    public static IReadOnlyList<ChainRank> Latest(IReadOnlyList<ChainTvlDay> rows)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var latest = rows.Max(row => row.Date);
        var byChain = rows.GroupBy(row => row.Chain).ToDictionary(group => group.Key, group => group.OrderBy(row => row.Date).ToList());

        var current = byChain
            .Select(pair => (Chain: pair.Key, Row: pair.Value.LastOrDefault(row => row.Date == latest)))
            .Where(pair => pair.Row is not null && pair.Row.Tvl > 0m)
            .Select(pair => (pair.Chain, Tvl: pair.Row!.Tvl))
            .ToList();
        var total = current.Sum(pair => pair.Tvl);

        return current
            .OrderByDescending(pair => pair.Tvl)
            .Select(pair => new ChainRank(
                pair.Chain,
                pair.Tvl,
                Change(byChain[pair.Chain], latest.AddDays(-7), pair.Tvl),
                Change(byChain[pair.Chain], latest.AddDays(-30), pair.Tvl),
                total > 0m ? pair.Tvl / total : 0m))
            .ToList();
    }

    // The percent change from the last value on or before the day and no more than the tolerance before it, or null when
    // there is none or it is zero.
    private static decimal? Change(IReadOnlyList<ChainTvlDay> rows, DateOnly day, decimal latestValue)
    {
        var earliest = day.AddDays(-ComparisonToleranceDays);
        var earlier = rows.LastOrDefault(row => row.Date <= day && row.Date >= earliest);
        return earlier is null || earlier.Tvl <= 0m ? null : (latestValue - earlier.Tvl) / earlier.Tvl * 100m;
    }
}
