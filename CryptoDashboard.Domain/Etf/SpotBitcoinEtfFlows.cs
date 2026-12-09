namespace CryptoDashboard.Domain.Etf;

/// <summary>
/// One spot Bitcoin ETF's holdings as its issuer reports them on one day: the shares outstanding and the bitcoin the
/// fund holds. The bitcoin held moves when the fund creates or redeems shares, so its change is the net bitcoin that
/// flowed in or out.
/// </summary>
public sealed record SpotBitcoinEtfHolding(DateOnly Date, string Ticker, decimal SharesOutstanding, decimal BitcoinHeld);

/// <summary>
/// The net flow of one fund between two holdings snapshots.
/// </summary>
/// <param name="Ticker">The fund's ticker.</param>
/// <param name="From">The day of the earlier snapshot.</param>
/// <param name="To">The day of the later snapshot.</param>
/// <param name="SharesChange">The change of the shares outstanding. Positive when shares were created.</param>
/// <param name="BitcoinChange">The change of the bitcoin held. Positive when money flowed in.</param>
/// <param name="NetFlowUsd">The bitcoin change valued at the bitcoin close of <see cref="To"/>, in US dollars; null when that close is not known.</param>
public sealed record SpotBitcoinEtfFlow(
    string Ticker,
    DateOnly From,
    DateOnly To,
    decimal SharesChange,
    decimal BitcoinChange,
    decimal? NetFlowUsd);

public static class SpotBitcoinEtfFlows
{
    /// <summary>
    /// The net flow of each fund between each pair of consecutive snapshots, newest last. A snapshot with the same day as
    /// the one before it is ignored. The flow is an estimate: the fund's sponsor fee also lowers its bitcoin each day, and
    /// the bitcoin is valued at one daily close rather than at the time of each creation or redemption.
    /// </summary>
    /// <param name="holdings">The snapshots of all funds.</param>
    /// <param name="bitcoinClose">The bitcoin close in US dollars, by day.</param>
    public static IReadOnlyList<SpotBitcoinEtfFlow> Compute(
        IReadOnlyList<SpotBitcoinEtfHolding> holdings,
        IReadOnlyDictionary<DateOnly, decimal> bitcoinClose)
    {
        var flows = new List<SpotBitcoinEtfFlow>();
        foreach (var fund in holdings.GroupBy(row => row.Ticker, StringComparer.Ordinal))
        {
            var snapshots = fund
                .GroupBy(row => row.Date)
                .OrderBy(group => group.Key)
                .Select(group => group.Last())
                .ToList();

            for (var i = 1; i < snapshots.Count; i++)
            {
                var before = snapshots[i - 1];
                var after = snapshots[i];
                var bitcoinChange = after.BitcoinHeld - before.BitcoinHeld;
                decimal? usd = bitcoinClose.TryGetValue(after.Date, out var close) ? bitcoinChange * close : null;
                flows.Add(new SpotBitcoinEtfFlow(
                    fund.Key,
                    before.Date,
                    after.Date,
                    after.SharesOutstanding - before.SharesOutstanding,
                    bitcoinChange,
                    usd));
            }
        }

        return flows.OrderBy(flow => flow.To).ThenBy(flow => flow.Ticker, StringComparer.Ordinal).ToList();
    }

    /// <summary>The total net flow in US dollars of all funds whose flow is known, over the given flows.</summary>
    public static decimal? TotalUsd(IEnumerable<SpotBitcoinEtfFlow> flows)
    {
        var known = flows.Where(flow => flow.NetFlowUsd is not null).ToList();
        return known.Count == 0 ? null : known.Sum(flow => flow.NetFlowUsd!.Value);
    }
}
