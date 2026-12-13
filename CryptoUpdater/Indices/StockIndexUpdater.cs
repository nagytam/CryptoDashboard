using CryptoDashboard.Domain.StockIndices;

namespace CryptoUpdater;

/// <summary>
/// Keeps the stock index files up to date: one candle file per index of <see cref="StockIndexCatalog"/>, e.g. indices/GSPC.txt.gz.
/// Each index is updated on its own, so a failing index is logged and counted, and the others are still updated.
/// </summary>
internal sealed class StockIndexUpdater(string directory, SymbolHistoryUpdater historyUpdater, ICandleSource candleSource)
{
    // Yahoo is polite: a short pause after each index.
    private const int DelayBetweenIndicesMilliseconds = 500;

    /// <summary>Returns whether any stored index file changed, and how many indices failed.</summary>
    /// <param name="startDate">The first day to download for an index whose file does not exist yet.</param>
    /// <param name="today">The current UTC day, which has not ended and is never stored.</param>
    public async Task<(bool Changed, int Failures)> UpdateAsync(DateOnly startDate, DateOnly today)
    {
        Directory.CreateDirectory(directory);
        var changed = false;
        var failures = 0;

        foreach (var code in StockIndexCatalog.All.Select(index => index.Code))
        {
            try
            {
                changed |= await historyUpdater.UpdateAsync(candleSource, code, directory, startDate, today);
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"[indices {code}] failed: {ex.Message}");
            }

            await Task.Delay(DelayBetweenIndicesMilliseconds);
        }

        return (changed, failures);
    }
}
