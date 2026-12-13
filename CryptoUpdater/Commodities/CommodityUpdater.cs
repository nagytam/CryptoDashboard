using CryptoDashboard.Domain.Commodities;

namespace CryptoUpdater;

/// <summary>
/// Keeps the commodity files up to date: one candle file per commodity of <see cref="CommodityCatalog"/>, e.g. commodities/GOLD.txt.gz.
/// Each commodity is updated on its own, so a failing one is logged and counted, and the others are still updated.
/// </summary>
internal sealed class CommodityUpdater(string directory, SymbolHistoryUpdater historyUpdater, ICandleSource candleSource)
{
    // Yahoo is polite: a short pause after each series.
    private const int DelayBetweenSeriesMilliseconds = 500;

    /// <summary>Returns whether any stored commodity file changed, and how many commodities failed.</summary>
    /// <param name="startDate">The first day to download for a commodity whose file does not exist yet.</param>
    /// <param name="today">The current UTC day, which has not ended and is never stored.</param>
    public async Task<(bool Changed, int Failures)> UpdateAsync(DateOnly startDate, DateOnly today)
    {
        Directory.CreateDirectory(directory);
        var changed = false;
        var failures = 0;

        foreach (var code in CommodityCatalog.All.Select(commodity => commodity.Code))
        {
            try
            {
                changed |= await historyUpdater.UpdateAsync(candleSource, code, directory, startDate, today);
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"[commodities {code}] failed: {ex.Message}");
            }

            await Task.Delay(DelayBetweenSeriesMilliseconds);
        }

        return (changed, failures);
    }
}
