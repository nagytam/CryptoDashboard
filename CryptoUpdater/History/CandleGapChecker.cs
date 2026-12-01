using CryptoDashboard.Domain.Prices;

namespace CryptoUpdater;

/// <summary>
/// Gaps: days with no candle between two stored days. Every gap is logged. A gap that this update creates in a file
/// that already existed throws, so nothing is written. Gaps already in the stored file, and all gaps of a new file,
/// are only logged: they are facts of the source, not of this run.
/// </summary>
internal static class CandleGapChecker
{
    /// <param name="source">The source name, for the log.</param>
    /// <param name="symbol">The symbol, for the log.</param>
    /// <param name="storedDates">The dates in the file before this update.</param>
    /// <param name="dates">The dates in the file after this update.</param>
    public static void Check(string source, string symbol, IEnumerable<DateOnly> storedDates, IEnumerable<DateOnly> dates)
    {
        var hadStoredRows = storedDates.Any();
        var gapsBefore = CandleRules.MissingRanges(storedDates).ToHashSet();
        var gaps = CandleRules.MissingRanges(dates);
        foreach (var (from, to) in gaps)
        {
            Console.Error.WriteLine($"[{source} {symbol}] gap: {(to.DayNumber - from.DayNumber + 1)} missing day(s) from {from:yyyy-MM-dd} to {to:yyyy-MM-dd}.");
        }

        var newGaps = gaps.Where(gap => !gapsBefore.Contains(gap)).ToList();
        if (hadStoredRows && newGaps.Count > 0)
        {
            var (from, to) = newGaps[0];
            throw new InvalidOperationException(
                $"{source} {symbol}: the update creates {newGaps.Count} gap(s) in the stored file, first from {from:yyyy-MM-dd} to {to:yyyy-MM-dd}. Nothing is stored.");
        }
    }
}
