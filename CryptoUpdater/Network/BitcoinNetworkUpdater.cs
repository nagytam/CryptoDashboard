using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater;

/// <summary>
/// Downloads the daily Bitcoin network figures from the blockchain.info charts API and writes them to network/BitcoinNetwork.txt.gz,
/// one row per day: Date;HashRateThs;Difficulty;Transactions;FeesUsd;UniqueAddresses. The whole history is downloaded on every
/// run, as the series are short. The day that has not ended yet is left out, and a day a chart does not have is an empty cell.
/// </summary>
internal sealed class BitcoinNetworkUpdater(HttpClient http)
{
    private const string ChartUrl = "https://api.blockchain.info/charts";

    // The blockchain.info chart of each column, in the order of the file.
    private static readonly string[] Charts = ["hash-rate", "difficulty", "n-transactions", "transaction-fees-usd", "n-unique-addresses"];

    private const string Header = "Date;HashRateThs;Difficulty;Transactions;FeesUsd;UniqueAddresses";

    /// <summary>Returns true when the stored file changed. Throws when a chart cannot be read, so the stored file is kept.</summary>
    /// <param name="path">The file to write, under the output directory.</param>
    /// <param name="today">The current UTC day, which has not ended and is never stored.</param>
    public async Task<bool> UpdateAsync(string path, DateOnly today)
    {
        var columns = new List<Dictionary<long, decimal>>();
        foreach (var chart in Charts)
        {
            columns.Add(await FetchChartAsync(chart));
        }

        var todayStart = new DateTimeOffset(today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        var days = columns.SelectMany(column => column.Keys).Where(day => day < todayStart).Distinct().OrderBy(day => day).ToList();
        if (days.Count == 0)
        {
            throw new InvalidOperationException("blockchain.info returned no days.");
        }

        var rows = new List<string> { Header };
        foreach (var day in days)
        {
            var cells = columns.Select(column => column.TryGetValue(day, out var value) ? value.ToString(CultureInfo.InvariantCulture) : string.Empty);
            var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(day).UtcDateTime);
            rows.Add($"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)};{string.Join(';', cells)}");
        }

        var changed = true;
        if (File.Exists(path))
        {
            changed = !GzipFile.ReadLines(path).SequenceEqual(rows);
        }

        if (changed)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await GzipFile.WriteLinesAsync(path, rows);
        }

        Console.WriteLine($"[network] {days.Count} day(s), changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>The chart's values by the Unix time of the day (the start of the UTC day), in the chart's unit.</summary>
    private async Task<Dictionary<long, decimal>> FetchChartAsync(string chart)
    {
        using var response = await http.GetAsync($"{ChartUrl}/{chart}?timespan=all&sampled=false&format=json");
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var values = new Dictionary<long, decimal>();
        foreach (var point in doc.RootElement.GetProperty("values").EnumerateArray())
        {
            var time = point.GetProperty("x").GetInt64();
            var raw = point.GetProperty("y").GetRawText();
            values[time - time % 86_400] = decimal.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        if (values.Count == 0)
        {
            throw new InvalidOperationException($"blockchain.info returned no values for {chart}.");
        }

        return values;
    }
}
