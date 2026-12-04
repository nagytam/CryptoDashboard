using System.Globalization;
using CryptoDashboard.Domain.Stocks;

namespace CryptoDashboard.Infrastructure.Stocks;

/// <summary>
/// Reads the semicolon-separated fundamentals file written by CryptoUpdater. The first line names the columns, and the
/// columns are read by name, so a column the file does not have reads as empty. An empty value is an unknown figure.
/// </summary>
public static class StockFundamentalsCsv
{
    /// <summary>Reads one company per line, in the order of the file. Blank lines are skipped.</summary>
    public static List<StockFundamentals> ReadRows(TextReader reader)
    {
        var header = reader.ReadLine()?.Split(';') ?? [];
        var columns = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < header.Length; i++)
        {
            columns.TryAdd(header[i].Trim(), i);
        }

        var rows = new List<StockFundamentals>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0)
            {
                continue;
            }

            var values = line.Split(';');
            string? Text(string column) =>
                columns.TryGetValue(column, out var index) && index < values.Length ? values[index] : null;
            decimal? Number(string column) => ParseDecimal(Text(column));

            rows.Add(new StockFundamentals(
                Rank: (int)(Number("Rank") ?? throw new FormatException("A company line has no rank.")),
                Symbol: Text("Symbol") ?? "",
                Name: Text("Name") ?? "",
                Exchange: Text("Exchange") ?? "",
                Sector: Text("Sector") ?? "",
                Industry: Text("Industry") ?? "",
                Employees: ParseDecimal(Text("Employees")) is { } employees ? (long)employees : null,
                MarketCap: Number("MarketCap"),
                SharesOutstanding: Number("SharesOutstanding"),
                Recommendation: Text("Recommendation") ?? "",
                AsOf: ParseDate(Text("AsOf")) ?? default,
                Valuation: new StockValuation(
                    TrailingPe: Number("TrailingPe"),
                    ForwardPe: Number("ForwardPe"),
                    TrailingEps: Number("TrailingEps"),
                    ForwardEps: Number("ForwardEps"),
                    PriceToBook: Number("PriceToBook"),
                    DividendYieldPercent: Number("DividendYieldPercent"),
                    Beta: Number("Beta"),
                    FiftyTwoWeekHigh: Number("FiftyTwoWeekHigh"),
                    FiftyTwoWeekLow: Number("FiftyTwoWeekLow"),
                    AnalystTargetPrice: Number("AnalystTargetPrice")),
                Financials: new StockFinancials(
                    Revenue: Number("Revenue"),
                    RevenueGrowthPercent: Number("RevenueGrowthPercent"),
                    GrossMarginPercent: Number("GrossMarginPercent"),
                    OperatingMarginPercent: Number("OperatingMarginPercent"),
                    ProfitMarginPercent: Number("ProfitMarginPercent"),
                    ReturnOnEquityPercent: Number("ReturnOnEquityPercent"),
                    TotalDebt: Number("TotalDebt"),
                    TotalCash: Number("TotalCash"),
                    FreeCashFlow: Number("FreeCashFlow"))));
        }

        return rows;
    }

    private static decimal? ParseDecimal(string? text) =>
        !string.IsNullOrWhiteSpace(text) && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

    private static DateOnly? ParseDate(string? text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}
