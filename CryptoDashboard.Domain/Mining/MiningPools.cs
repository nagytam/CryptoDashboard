namespace CryptoDashboard.Domain.Mining;

/// <summary>
/// One mining pool's blocks over the week before a day's snapshot. The source counts the blocks each pool found in the
/// last seven days, so the shares of one snapshot add up to 100 percent.
/// </summary>
public sealed record MiningPoolDay(DateOnly Date, string Pool, int Blocks);

/// <summary>One pool's share of the blocks of a snapshot.</summary>
/// <param name="Pool">The pool's name.</param>
/// <param name="Blocks">The blocks the pool found in the window.</param>
/// <param name="SharePercent">The pool's share of all blocks in the window, in percent.</param>
public sealed record MiningPoolShare(string Pool, int Blocks, decimal SharePercent);

public static class MiningPoolMetrics
{
    /// <summary>The pools of the snapshot on the given day, largest first, with their shares. Empty when the day has no snapshot.</summary>
    public static IReadOnlyList<MiningPoolShare> Shares(IReadOnlyList<MiningPoolDay> rows, DateOnly date)
    {
        var day = rows.Where(row => row.Date == date && row.Blocks > 0).ToList();
        var total = day.Sum(row => (decimal)row.Blocks);
        if (total <= 0m)
        {
            return [];
        }

        return day
            .OrderByDescending(row => row.Blocks)
            .ThenBy(row => row.Pool, StringComparer.Ordinal)
            .Select(row => new MiningPoolShare(row.Pool, row.Blocks, row.Blocks / total * 100m))
            .ToList();
    }

    /// <summary>The share of the largest pools together, in percent. Zero for an empty list.</summary>
    public static decimal TopShare(IReadOnlyList<MiningPoolShare> shares, int count) =>
        shares.Take(Math.Max(0, count)).Sum(share => share.SharePercent);

    /// <summary>
    /// The Nakamoto coefficient of the snapshot: the fewest pools that together found more than half of the blocks. A low
    /// number means the blocks are concentrated. Zero for an empty list.
    /// </summary>
    public static int NakamotoCoefficient(IReadOnlyList<MiningPoolShare> shares)
    {
        decimal running = 0m;
        for (var i = 0; i < shares.Count; i++)
        {
            running += shares[i].SharePercent;
            if (running > 50m)
            {
                return i + 1;
            }
        }

        return shares.Count > 0 ? shares.Count : 0;
    }
}

/// <summary>
/// The Bitcoin difficulty adjustment in progress on a day, from mempool.space: how far the current retarget period has
/// got, the change the network expects at the next retarget, and when it is expected.
/// </summary>
/// <param name="Date">The day of the snapshot.</param>
/// <param name="ProgressPercent">The share of the current 2016-block period that has been mined.</param>
/// <param name="EstimatedChangePercent">The expected change of the difficulty at the next retarget, in percent.</param>
/// <param name="RemainingBlocks">The blocks left until the next retarget.</param>
/// <param name="EstimatedRetargetDate">The day the next retarget is expected.</param>
/// <param name="PreviousChangePercent">The change of the difficulty at the last retarget, in percent.</param>
public sealed record DifficultyAdjustmentDay(
    DateOnly Date,
    decimal ProgressPercent,
    decimal EstimatedChangePercent,
    int RemainingBlocks,
    DateOnly EstimatedRetargetDate,
    decimal PreviousChangePercent);
