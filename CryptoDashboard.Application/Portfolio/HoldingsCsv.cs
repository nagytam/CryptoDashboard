using System.Globalization;
using System.Text;
using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>
/// The holdings as a spreadsheet: the stored fields, and the price, value, cost and profit or loss in US dollars as the
/// portfolio valued them.
/// </summary>
public static class HoldingsCsv
{
    public static readonly IReadOnlyList<string> Headers =
    [
        "Symbol", "Name", "Kind", "Institute", "Account", "Amount", "Purchase date", "Cost price", "Currency", "Note",
        "Status", "Price (USD)", "Value (USD)", "Cost (USD)", "Profit or loss (USD)",
    ];

    /// <summary>
    /// RFC 4180 CSV with a header row, one row per holding in the order given, using "." as the decimal separator.
    /// Fields with a comma, quote or line break are quoted. Empty where a value is not known.
    /// </summary>
    public static string ToCsv(IEnumerable<HoldingLine> lines)
    {
        var text = new StringBuilder();
        text.Append(string.Join(',', Headers)).Append("\r\n");

        foreach (var line in lines)
        {
            var holding = line.Holding;
            var fields = new[]
            {
                Escape(holding.Symbol),
                Escape(holding.Name ?? string.Empty),
                Escape(HoldingsXml.KindText(holding.Kind)),
                Escape(holding.Institute ?? string.Empty),
                Escape(holding.Account ?? string.Empty),
                Number(holding.Amount),
                holding.PurchaseDate is { } date ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty,
                holding.CostPrice is { } cost ? Number(cost) : string.Empty,
                Escape(holding.Currency),
                Escape(holding.Note ?? string.Empty),
                line.Status.ToString(),
                line.Price is { } price ? Number(price.Price) : string.Empty,
                line.Value is { } value ? Number(value) : string.Empty,
                line.Cost is { } costUsd ? Number(costUsd) : string.Empty,
                line.ProfitLoss is { } profit ? Number(profit) : string.Empty,
            };

            text.Append(string.Join(',', fields)).Append("\r\n");
        }

        return text.ToString();
    }

    /// <summary>The CSV as UTF-8 with a byte order mark, so spreadsheet programs read accented names correctly.</summary>
    public static byte[] ToFileBytes(string csv) => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv)];

    /// <summary>A file name such as "cryptodashboard-holdings-2026-12-07.csv".</summary>
    public static string FileName(DateOnly day) =>
        $"cryptodashboard-holdings-{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.csv";

    private static string Number(decimal value) => value.ToString("0.##########", CultureInfo.InvariantCulture);

    private static string Escape(string field) =>
        field.IndexOfAny([',', '"', '\r', '\n']) < 0 ? field : "\"" + field.Replace("\"", "\"\"") + "\"";
}
