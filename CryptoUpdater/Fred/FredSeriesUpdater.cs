using System.Globalization;
using System.Net;

namespace CryptoUpdater;

/// <summary>A FRED series that no longer exists (HTTP 404). The run logs it and keeps the stored rows, so it is not a failure of the run.</summary>
internal sealed class FredSeriesWithdrawnException(string message) : Exception(message);

/// <summary>Downloads a FRED series and writes it as "Date;Value" rows.</summary>
internal sealed class FredSeriesUpdater(HttpClient http)
{
    private const string CsvUrl = "https://fred.stlouisfed.org/graph/fredgraph.csv";

    /// <summary>Returns true when the stored FRED series changed.</summary>
    /// <param name="outputDir">The output directory the file name is relative to.</param>
    /// <param name="seriesId">The FRED series id, e.g. M2SL.</param>
    /// <param name="fileName">The file name, relative to <paramref name="outputDir"/>.</param>
    public async Task<bool> UpdateAsync(string outputDir, string seriesId, string fileName)
    {
        var path = Path.Combine(outputDir, fileName);

        // The series is short and FRED returns all of it, so the file is rebuilt from each download.
        var url = $"{CsvUrl}?id={Uri.EscapeDataString(seriesId)}";
        using var response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            // FRED withdraws some series (DEXHUUS, the forint rate, was withdrawn). The stored rows are kept.
            throw new FredSeriesWithdrawnException($"FRED has no series {seriesId} (HTTP 404).");
        }

        response.EnsureSuccessStatusCode();

        // Rows look like "2026-10-01,23532.8". The header and rows without a value (FRED writes "." for those) are skipped.
        var rows = new List<string> { "Date;Value" };
        using var reader = new StringReader(await response.Content.ReadAsStringAsync());
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split(',');
            if (parts.Length != 2
                || !DateOnly.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || !decimal.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                continue;
            }

            rows.Add($"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)};{value.ToString(CultureInfo.InvariantCulture)}");
        }

        // An empty download would wipe the stored series, so treat it as a failure.
        if (rows.Count == 1)
        {
            throw new InvalidOperationException($"FRED returned no observations for {seriesId}.");
        }

        var changed = true;
        if (File.Exists(path))
        {
            changed = !GzipFile.ReadLines(path).SequenceEqual(rows);
        }

        if (changed)
        {
            await GzipFile.WriteLinesAsync(path, rows);
        }

        Console.WriteLine($"[{seriesId}] {rows.Count - 1} observation(s), changed: {changed} -> {path}");
        return changed;
    }
}
