using CryptoDashboard.Domain.Holders;

namespace CryptoUpdater;

/// <summary>
/// Keeps LargestHolders.txt.gz up to date: the largest holder of each coin, read from its source on every run. A coin whose
/// source fails keeps the row stored for it before, so one unreachable explorer does not drop a coin from the page. The
/// failure is logged and counted. The file is written only when its content changed.
/// </summary>
internal sealed class LargestHolderUpdater(string path, IReadOnlyList<IHolderSource> sources)
{
    /// <summary>Returns the number of failed sources, and whether the file changed.</summary>
    /// <param name="today">The current UTC day, the day the holders are dated with.</param>
    public async Task<(bool Changed, int Failures)> UpdateAsync(DateOnly today)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var stored = LargestHolderFile.Read(path);
        var rows = new List<LargestHolder>();
        var failures = 0;

        foreach (var source in sources)
        {
            try
            {
                var top = await source.FetchTopAsync();
                rows.Add(new LargestHolder(source.Symbol, source.SourceName, top.Address, top.Balance, top.Label, top.IsContract, today));
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"[holders {source.Symbol} {source.SourceName}] failed: {ex.Message}");
                if (stored.FirstOrDefault(row => row.Symbol == source.Symbol && row.Source == source.SourceName) is { } previous)
                {
                    rows.Add(previous);
                }
            }
        }

        if (rows.Count == 0)
        {
            return (false, failures);
        }

        var lines = LargestHolderFile.Lines(rows);
        if (File.Exists(path) && GzipFile.ReadLines(path).SequenceEqual(lines))
        {
            return (false, failures);
        }

        await GzipFile.WriteLinesAsync(path, lines);
        Console.WriteLine($"[holders] largest holders as of {today:yyyy-MM-dd}: {string.Join(", ", rows.Select(row => $"{row.Symbol} {row.Address}"))} -> {path}");
        return (true, failures);
    }
}
