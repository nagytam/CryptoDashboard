using System.Diagnostics.CodeAnalysis;

namespace CryptoUpdater;

/// <summary>Brings the history file of one coin up to date from one candle source.</summary>
internal sealed class SymbolHistoryUpdater
{
    /// <summary>Returns true when the stored history changed.</summary>
    /// <param name="source">The candle source to fetch from.</param>
    /// <param name="symbol">The local symbol, e.g. BTCUSDT.</param>
    /// <param name="directory">The directory the history file is in.</param>
    /// <param name="startDate">The first day to download when the file does not exist yet.</param>
    /// <param name="today">The current UTC day, which has not ended and is never stored.</param>
    [SuppressMessage("Minor Code Smell", "S2325", Justification = "The updaters receive this as a collaborator, like their others.")]
    public async Task<bool> UpdateAsync(ICandleSource source, string symbol, string directory, DateOnly startDate, DateOnly today)
    {
        var path = Path.Combine(directory, $"{symbol}.txt.gz");
        var earliestDay = source.EarliestDay(symbol);

        // Existing rows keyed by date, so re-fetched days replace older copies.
        var rows = CandleHistoryFile.Read(path);

        // Fetch from the last stored day (it is refreshed too), or from the first day of the history for a new file.
        var fetchFrom = rows.Count > 0 ? rows.Keys.Max() : earliestDay ?? startDate;

        var before = new Dictionary<DateOnly, string>(rows);

        var fetched = await source.FetchAsync(symbol, fetchFrom, today);
        var newDates = fetched.Select(f => f.Date).ToHashSet();

        // A stored file that starts after the earliest day is extended back to it. The older days are fetched once:
        // afterwards the file starts on the earliest day and nothing more is requested for them. Their large moves are
        // not checked: the early history of the altcoins has real one-day moves of over 50 % (December 2017).
        if (rows.Count > 0 && earliestDay is { } earliest && rows.Keys.Min() > earliest)
        {
            fetched.AddRange(await source.FetchAsync(symbol, earliest, rows.Keys.Min().AddDays(-1)));
        }

        foreach (var (date, line) in fetched)
        {
            rows[date] = line;
        }

        // A candle is final only once its UTC day has ended. The day still open is never stored, not even as a
        // row left over from an earlier run, so no provisional price is published as a close. It is fetched again
        // on a later run, once it has closed.
        foreach (var date in rows.Keys.Where(date => date >= today).ToList())
        {
            rows.Remove(date);
        }

        CandleValidator.Validate(source.Name, symbol, rows, newDates);
        // A gap is only a fault where the source has every day. A stock market is closed on weekends and holidays.
        if (source.TradesEveryDay)
        {
            CandleGapChecker.Check(source.Name, symbol, before.Keys, rows.Keys);
        }

        var changed = rows.Count != before.Count
            || rows.Any(kv => !before.TryGetValue(kv.Key, out var old) || old != kv.Value);
        LogRevisions(source.Name, symbol, rows, before);

        await CandleHistoryFile.WriteAsync(path, rows.Values);

        Console.WriteLine($"[{source.Name} {symbol}] {fetched.Count} candle(s) fetched, {rows.Count} total, changed: {changed} -> {path}");
        return changed;
    }

    // Days that were already stored and now carry different values are logged with both copies, so a revision
    // is visible in the workflow log. Only the first few are printed, to keep the log short.
    private static void LogRevisions(string source, string symbol, SortedDictionary<DateOnly, string> rows, Dictionary<DateOnly, string> before)
    {
        var revised = rows
            .Where(kv => before.TryGetValue(kv.Key, out var old) && old != kv.Value)
            .ToList();
        foreach (var (date, line) in revised.Take(10))
        {
            Console.WriteLine($"[{source} {symbol}] {date:yyyy-MM-dd} revised: {before[date]} -> {line}");
        }

        if (revised.Count > 10)
        {
            Console.WriteLine($"[{source} {symbol}] {revised.Count - 10} more revised day(s) not shown.");
        }
    }
}
