using System.Globalization;
using System.Text;
using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>
/// The holdings as a spreadsheet: the stored fields, and the price, value, cost and profit or loss in US dollars as the
/// portfolio valued them. The valued columns are written for reading only; an import ignores them.
/// </summary>
public static class HoldingsCsv
{
    public static readonly IReadOnlyList<string> Headers =
    [
        "Symbol", "Name", "Kind", "Institute", "Account", "Amount", "Purchase date", "Cost price", "Currency", "Manual price",
        "Note", "Status", "Price (USD)", "Value (USD)", "Cost (USD)", "Profit or loss (USD)",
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
                Escape(HoldingReader.KindText(holding.Kind)),
                Escape(holding.Institute ?? string.Empty),
                Escape(holding.Account ?? string.Empty),
                Number(holding.Amount),
                holding.PurchaseDate is { } date ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty,
                holding.CostPrice is { } cost ? Number(cost) : string.Empty,
                Escape(holding.Currency),
                holding.ManualPrice is { } manual ? Number(manual) : string.Empty,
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

    /// <summary>
    /// Reads holdings from CSV text with a header row. The columns are found by their names, in any order, and
    /// columns that are not known are ignored. <c>Symbol</c> and <c>Amount</c> must be present; every other field is
    /// optional. A row that is blank is skipped. Valid rows are returned even when others are rejected.
    /// </summary>
    public static HoldingsImport Parse(string csv, IReadOnlyDictionary<string, HoldingKind> knownSymbols)
    {
        var rows = ParseRows(csv.TrimStart('\uFEFF'));
        if (rows.Count == 0)
        {
            return new HoldingsImport([], [new ImportIssue(0, ImportProblem.MissingColumn, "Symbol")]);
        }

        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < rows[0].Count; i++)
        {
            columns.TryAdd(rows[0][i].Trim(), i);
        }

        foreach (var required in new[] { "Symbol", "Amount" })
        {
            if (!columns.ContainsKey(required))
            {
                return new HoldingsImport([], [new ImportIssue(0, ImportProblem.MissingColumn, required)]);
            }
        }

        var holdings = new List<Holding>();
        var issues = new List<ImportIssue>();
        var position = 0;
        foreach (var row in rows.Skip(1))
        {
            if (row.All(field => field.Trim().Length == 0))
            {
                continue;
            }

            position++;
            string? Field(string column) =>
                columns.TryGetValue(column, out var index) && index < row.Count && row[index].Trim() is { Length: > 0 } text
                    ? text
                    : null;

            var result = HoldingReader.Read(new HoldingRecord(
                Symbol: Field("Symbol"),
                Kind: Field("Kind"),
                Name: Field("Name"),
                ManualPrice: Field("Manual price"),
                Amount: Field("Amount"),
                PurchaseDate: Field("Purchase date"),
                CostPrice: Field("Cost price"),
                Currency: Field("Currency"),
                StockExchange: null,
                Note: Field("Note"),
                Institute: Field("Institute"),
                Account: Field("Account")), knownSymbols);

            if (result.Problem is { } problem)
            {
                issues.Add(new ImportIssue(position, problem, result.Detail));
            }
            else
            {
                holdings.Add(result.Holding!);
            }
        }

        return new HoldingsImport(holdings, issues);
    }

    /// <summary>
    /// Splits CSV text into rows of fields. Quoted fields may hold commas, line breaks and doubled quotes; both "\r\n"
    /// and "\n" end a row.
    /// </summary>
    private static List<List<string>> ParseRows(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            if (quoted)
            {
                if (character == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    field.Append(character);
                }

                continue;
            }

            switch (character)
            {
                case '"':
                    quoted = true;
                    break;
                case ',':
                    row.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    row.Add(field.ToString());
                    field.Clear();
                    rows.Add(row);
                    row = [];
                    break;
                default:
                    field.Append(character);
                    break;
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row);
        }

        return rows;
    }

    private static string Number(decimal value) => value.ToString("0.##########", CultureInfo.InvariantCulture);

    private static string Escape(string field) =>
        field.IndexOfAny([',', '"', '\r', '\n']) < 0 ? field : "\"" + field.Replace("\"", "\"\"") + "\"";
}
