using System.Globalization;
using System.Text;

namespace CryptoDashboard.Application.History;

/// <summary>The columns of a price history export, shared by the CSV and the Excel file.</summary>
public static class PriceHistoryExport
{
    public static readonly IReadOnlyList<string> Headers =
    [
        "Date", "Coin", "Source", "Open", "High", "Low", "Close", "Change (%)", "Volume (coins)",
    ];

    /// <summary>
    /// RFC 4180 CSV with a header row, in the order of the rows, using "." as the decimal separator so the
    /// numbers parse the same on every machine. Fields with a comma, quote or line break are quoted.
    /// </summary>
    public static string ToCsv(IEnumerable<PriceHistoryRow> rows)
    {
        var text = new StringBuilder();
        text.Append(string.Join(',', Headers)).Append("\r\n");

        foreach (var row in rows)
        {
            text.Append(row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
                .Append(Escape(row.Coin)).Append(',')
                .Append(Escape(row.Source)).Append(',')
                .Append(Number(row.Open)).Append(',')
                .Append(Number(row.High)).Append(',')
                .Append(Number(row.Low)).Append(',')
                .Append(Number(row.Close)).Append(',')
                .Append(row.ChangePercent is { } change ? change.ToString("0.####", CultureInfo.InvariantCulture) : string.Empty).Append(',')
                .Append(Number(row.Volume))
                .Append("\r\n");
        }

        return text.ToString();
    }

    /// <summary>A file name such as "BTC-price-history.csv".</summary>
    public static string FileName(string coin, string extension) => $"{coin}-price-history.{extension}";

    private static string Number(decimal value) => value.ToString("0.##########", CultureInfo.InvariantCulture);

    private static string Escape(string field) =>
        field.IndexOfAny([',', '"', '\r', '\n']) < 0 ? field : "\"" + field.Replace("\"", "\"\"") + "\"";
}
