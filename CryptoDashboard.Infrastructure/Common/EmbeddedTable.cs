using System.Globalization;
using System.IO.Compression;
using System.Reflection;

namespace CryptoDashboard.Infrastructure.Common;

/// <summary>
/// Reads a gzip-compressed, semicolon-separated file that CryptoUpdater writes and that is embedded into this assembly.
/// The first line is the header and is skipped. A row with the wrong number of cells is skipped too, so one bad line
/// does not hide the rest. An empty cell is a missing value.
/// </summary>
internal static class EmbeddedTable
{
    /// <summary>The rows of a file, one array of cells per row, in file order. An empty list when the resource is not embedded.</summary>
    /// <param name="assembly">The assembly whose manifest resources hold the file.</param>
    /// <param name="resourceName">The logical name of the file, e.g. <c>supply/CoinSupply.txt.gz</c>.</param>
    /// <param name="columns">The number of cells of a valid row.</param>
    public static IReadOnlyList<string[]> Rows(Assembly assembly, string resourceName, int columns)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return [];
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        var rows = new List<string[]>();
        var header = true;
        while (reader.ReadLine() is { } line)
        {
            if (header)
            {
                header = false;
                continue;
            }

            var cells = line.Split(';');
            if (cells.Length == columns)
            {
                rows.Add(cells);
            }
        }

        return rows;
    }

    /// <summary>A number cell, or null when it is empty or not a number.</summary>
    public static decimal? Number(string cell) =>
        decimal.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    /// <summary>A date cell in the yyyy-MM-dd form, or null when it is not one.</summary>
    public static DateOnly? Date(string cell) =>
        DateOnly.TryParseExact(cell, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}
