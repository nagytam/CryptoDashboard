using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>The holdings after an import, and how many incoming holdings were added or skipped.</summary>
public sealed record HoldingsMergeResult(IReadOnlyList<Holding> Holdings, int Added, int Skipped);

/// <summary>
/// The rule that decides what an import does to the stored holdings. Kept out of the page so it can be tested.
/// </summary>
public static class HoldingsMerge
{
    /// <summary>
    /// Adds the incoming holdings to the current ones, or replaces the current ones when <paramref name="replace"/> is
    /// true. A holding already held is skipped, so importing the same file twice does not double the holdings.
    /// </summary>
    public static HoldingsMergeResult Merge(IReadOnlyList<Holding> current, IReadOnlyList<Holding> incoming, bool replace)
    {
        var merged = replace ? new List<Holding>() : current.ToList();
        var added = 0;
        var skipped = 0;
        foreach (var holding in incoming)
        {
            if (merged.Any(existing => HoldingRules.IsSameHolding(existing, holding)))
            {
                skipped++;
                continue;
            }

            merged.Add(holding);
            added++;
        }

        return new HoldingsMergeResult(merged, added, skipped);
    }
}
