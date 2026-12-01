using System.Globalization;

namespace CryptoUpdater;

/// <summary>A candle history file: a "Date;Open;High;Low;Close;Volume" header, then one line per day.</summary>
internal static class CandleHistoryFile
{
    public const string Header = "Date;Open;High;Low;Close;Volume";

    /// <summary>Reads the stored rows keyed by date. A missing file has no rows.</summary>
    public static SortedDictionary<DateOnly, string> Read(string path)
    {
        var rows = new SortedDictionary<DateOnly, string>();
        if (!File.Exists(path))
        {
            return rows;
        }

        foreach (var line in GzipFile.ReadLines(path))
        {
            if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
            {
                continue;
            }

            var date = DateOnly.ParseExact(line[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            rows[date] = line;
        }

        return rows;
    }

    /// <summary>Writes the header and the rows, in the order given.</summary>
    public static Task WriteAsync(string path, IEnumerable<string> rows) =>
        GzipFile.WriteLinesAsync(path, rows.Prepend(Header));
}
