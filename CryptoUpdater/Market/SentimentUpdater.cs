using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The Crypto Fear and Greed Index from alternative.me, the full history on every run, in sentiment/FearGreed.txt.gz.
/// Rows: Date;Value, the value from 0 (extreme fear) to 100 (extreme greed).
/// </summary>
internal sealed class SentimentUpdater(HttpClient http)
{
    public const string Header = "Date;Value";

    private const string Url = "https://api.alternative.me/fng/?limit=0&format=json";

    /// <summary>Returns true when the stored file changed. Throws when the source has no values, so the stored file is kept.</summary>
    public async Task<bool> UpdateAsync(string path)
    {
        using var index = await MarketHttp.GetJsonAsync(http, Url);
        var rows = Rows(index.RootElement).ToList();
        if (rows.Count == 0)
        {
            throw new InvalidOperationException("alternative.me returned no index values.");
        }

        var changed = await TableFile.WriteIfChangedAsync(path, Header, rows.Select(row => string.Join(';', row)));
        Console.WriteLine($"[sentiment] {rows.Count} day(s), changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>One row per day, oldest first. The index's timestamp is the start of its UTC day, in seconds.</summary>
    internal static List<string[]> Rows(JsonElement index)
    {
        var rows = new List<string[]>();
        foreach (var item in index.GetProperty("data").EnumerateArray())
        {
            var value = int.Parse(item.GetProperty("value").GetString()!, CultureInfo.InvariantCulture);
            if (value is < 0 or > 100)
            {
                continue;
            }

            var date = MarketHttp.DayOf(long.Parse(item.GetProperty("timestamp").GetString()!, CultureInfo.InvariantCulture));
            rows.Add([TableFile.Cell(date), value.ToString(CultureInfo.InvariantCulture)]);
        }

        return rows.OrderBy(row => row[0], StringComparer.Ordinal).ToList();
    }
}
