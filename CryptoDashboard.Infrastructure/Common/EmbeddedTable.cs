using System.Globalization;

namespace CryptoDashboard.Infrastructure.Common;

/// <summary>
/// Reads a semicolon-separated datafeed file that CryptoUpdater writes and that is stored in the datafeed database.
/// The first line is the header and is skipped. A row with the wrong number of cells is skipped too, so one bad line
/// does not hide the rest. An empty cell is a missing value.
/// </summary>
internal static class EmbeddedTable
{
    /// <summary>The rows of a file, one array of cells per row, in file order. An empty list when the file is not in the database.</summary>
    /// <param name="fileName">The name of the file, e.g. <c>supply/CoinSupply.txt.gz</c>.</param>
    /// <param name="columns">The number of cells of a valid row.</param>
    public static IReadOnlyList<string[]> Rows(string fileName, int columns)
    {
        using var reader = DataFeedStore.OpenText(fileName);
        if (reader is null)
        {
            return [];
        }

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
