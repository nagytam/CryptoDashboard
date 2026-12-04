using System.Globalization;
using CryptoDashboard.Domain.Stocks;

namespace CryptoUpdater;

/// <summary>
/// The stock market company list, StockFundamentals.txt.gz: a header line, then one company per line in rank order.
/// Its columns are read by name by the app, so they can be added to the end of the header in the future.
/// Unknown figures are empty. Percentages are percent values.
/// </summary>
internal static class StockFundamentalsFile
{
    public const string FileName = "StockFundamentals.txt.gz";

    public const string Header =
        "Rank;Symbol;Name;Exchange;Sector;Industry;Employees;MarketCap;SharesOutstanding;Recommendation;AsOf;" +
        "TrailingPe;ForwardPe;TrailingEps;ForwardEps;PriceToBook;DividendYieldPercent;Beta;FiftyTwoWeekHigh;" +
        "FiftyTwoWeekLow;AnalystTargetPrice;Revenue;RevenueGrowthPercent;GrossMarginPercent;OperatingMarginPercent;" +
        "ProfitMarginPercent;ReturnOnEquityPercent;TotalDebt;TotalCash;FreeCashFlow";

    /// <summary>
    /// Reads the day the stored list was taken for and its symbols, in rank order. A missing file has neither.
    /// </summary>
    public static (DateOnly? AsOf, List<string> Symbols) ReadSnapshot(string path)
    {
        if (!File.Exists(path))
        {
            return (null, []);
        }

        var lines = GzipFile.ReadLines(path);
        var columns = lines.Count > 0 ? lines[0].Split(';') : [];
        var symbolColumn = Array.IndexOf(columns, "Symbol");
        var asOfColumn = Array.IndexOf(columns, "AsOf");

        DateOnly? asOf = null;
        var symbols = new List<string>();
        foreach (var line in lines.Skip(1).Where(line => line.Length > 0))
        {
            var values = line.Split(';');
            if (symbolColumn >= 0 && symbolColumn < values.Length)
            {
                symbols.Add(values[symbolColumn]);
            }

            if (asOf is null && asOfColumn >= 0 && asOfColumn < values.Length
                && DateOnly.TryParseExact(values[asOfColumn], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                asOf = date;
            }
        }

        return (asOf, symbols);
    }

    /// <summary>The header and one line per company, in the order of the list.</summary>
    public static List<string> Lines(IEnumerable<StockFundamentals> companies)
    {
        var lines = new List<string> { Header };
        foreach (var company in companies)
        {
            lines.Add(string.Join(';',
                company.Rank.ToString(CultureInfo.InvariantCulture),
                company.Symbol,
                Clean(company.Name),
                Clean(company.Exchange),
                Clean(company.Sector),
                Clean(company.Industry),
                Number(company.Employees),
                Number(company.MarketCap),
                Number(company.SharesOutstanding),
                Clean(company.Recommendation),
                company.AsOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Number(company.Valuation.TrailingPe),
                Number(company.Valuation.ForwardPe),
                Number(company.Valuation.TrailingEps),
                Number(company.Valuation.ForwardEps),
                Number(company.Valuation.PriceToBook),
                Number(company.Valuation.DividendYieldPercent),
                Number(company.Valuation.Beta),
                Number(company.Valuation.FiftyTwoWeekHigh),
                Number(company.Valuation.FiftyTwoWeekLow),
                Number(company.Valuation.AnalystTargetPrice),
                Number(company.Financials.Revenue),
                Number(company.Financials.RevenueGrowthPercent),
                Number(company.Financials.GrossMarginPercent),
                Number(company.Financials.OperatingMarginPercent),
                Number(company.Financials.ProfitMarginPercent),
                Number(company.Financials.ReturnOnEquityPercent),
                Number(company.Financials.TotalDebt),
                Number(company.Financials.TotalCash),
                Number(company.Financials.FreeCashFlow)));
        }

        return lines;
    }

    private static string Number(decimal? value) =>
        value is { } number ? number.ToString(CultureInfo.InvariantCulture) : "";

    private static string Number(long? value) =>
        value is { } number ? number.ToString(CultureInfo.InvariantCulture) : "";

    private static string Clean(string text) =>
        text.Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ').Trim();
}
