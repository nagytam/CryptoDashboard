using System.Globalization;
using System.Text.Json;
using CryptoDashboard.Domain.Stocks;

namespace CryptoUpdater;

/// <summary>
/// The company profile and figures from the Yahoo Finance quoteSummary API. Yahoo asks for a crumb, a token that comes
/// with a cookie from fc.yahoo.com, so the client keeps the cookies of its HttpClient (a CookieContainer) and fetches the
/// crumb once. The client must be created with cookies enabled.
/// </summary>
internal sealed class YahooQuoteClient(HttpClient http)
{
    private const string CookieUrl = "https://fc.yahoo.com";
    private const string CrumbUrl = "https://query2.finance.yahoo.com/v1/test/getcrumb";
    private const string SummaryUrl = "https://query2.finance.yahoo.com/v10/finance/quoteSummary";

    private const string Modules = "price,summaryDetail,defaultKeyStatistics,financialData,assetProfile";

    private string? _crumb;

    /// <summary>
    /// Returns the company with its figures. The rank is 0: the caller ranks the companies. Throws when Yahoo has no
    /// quote for the symbol, or the quote is not in US dollars.
    /// </summary>
    /// <param name="symbol">The Yahoo ticker, e.g. AAPL or BRK-B.</param>
    /// <param name="asOf">The day the figures are stored for.</param>
    public async Task<StockFundamentals> FetchFundamentalsAsync(string symbol, DateOnly asOf)
    {
        var crumb = await GetCrumbAsync();
        var url = $"{SummaryUrl}/{Uri.EscapeDataString(symbol)}?modules={Modules}&crumb={Uri.EscapeDataString(crumb)}";
        using var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement.GetProperty("quoteSummary");
        if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
        {
            throw new InvalidOperationException($"Yahoo error: {error.GetRawText()}");
        }

        var result = root.GetProperty("result")[0];
        return Parse(symbol, result, asOf);
    }

    /// <summary>Builds the company from one quoteSummary result. Figures Yahoo does not have stay null.</summary>
    public static StockFundamentals Parse(string symbol, JsonElement result, DateOnly asOf)
    {
        var price = Module(result, "price");
        var summary = Module(result, "summaryDetail");
        var keyStatistics = Module(result, "defaultKeyStatistics");
        var financial = Module(result, "financialData");
        var profile = Module(result, "assetProfile");

        var currency = Text(price, "currency");
        if (currency is not null && currency != "USD")
        {
            throw new InvalidOperationException($"{symbol} is quoted in {currency}, not in US dollars.");
        }

        var employees = Raw(profile, "fullTimeEmployees");
        return new StockFundamentals(
            Rank: 0,
            Symbol: symbol,
            Name: Clean(Text(price, "longName") ?? Text(price, "shortName") ?? symbol),
            Exchange: Clean(Text(price, "fullExchangeName") ?? Text(price, "exchangeName") ?? ""),
            Sector: Clean(Text(profile, "sector") ?? ""),
            Industry: Clean(Text(profile, "industry") ?? ""),
            Employees: employees is { } count ? (long)count : null,
            MarketCap: Raw(price, "marketCap") ?? Raw(summary, "marketCap"),
            SharesOutstanding: Raw(keyStatistics, "sharesOutstanding"),
            Recommendation: Clean(Text(financial, "recommendationKey") ?? ""),
            AsOf: asOf,
            Valuation: new StockValuation(
                TrailingPe: Raw(summary, "trailingPE"),
                ForwardPe: Raw(summary, "forwardPE"),
                TrailingEps: Raw(keyStatistics, "trailingEps"),
                ForwardEps: Raw(keyStatistics, "forwardEps"),
                PriceToBook: Raw(keyStatistics, "priceToBook"),
                DividendYieldPercent: Percent(Raw(summary, "dividendYield")),
                Beta: Raw(summary, "beta") ?? Raw(keyStatistics, "beta"),
                FiftyTwoWeekHigh: Raw(summary, "fiftyTwoWeekHigh"),
                FiftyTwoWeekLow: Raw(summary, "fiftyTwoWeekLow"),
                AnalystTargetPrice: Raw(financial, "targetMeanPrice")),
            Financials: new StockFinancials(
                Revenue: Raw(financial, "totalRevenue"),
                RevenueGrowthPercent: Percent(Raw(financial, "revenueGrowth")),
                GrossMarginPercent: Percent(Raw(financial, "grossMargins")),
                OperatingMarginPercent: Percent(Raw(financial, "operatingMargins")),
                ProfitMarginPercent: Percent(Raw(financial, "profitMargins")),
                ReturnOnEquityPercent: Percent(Raw(financial, "returnOnEquity")),
                TotalDebt: Raw(financial, "totalDebt"),
                TotalCash: Raw(financial, "totalCash"),
                FreeCashFlow: Raw(financial, "freeCashflow")));
    }

    private async Task<string> GetCrumbAsync()
    {
        if (_crumb is not null)
        {
            return _crumb;
        }

        // The cookie comes with this response. Its status is not checked: the answer is a 404 page with the cookie set.
        using (await http.GetAsync(CookieUrl))
        {
        }

        using var response = await http.GetAsync(CrumbUrl);
        response.EnsureSuccessStatusCode();
        var crumb = (await response.Content.ReadAsStringAsync()).Trim();
        if (crumb.Length == 0)
        {
            throw new InvalidOperationException("Yahoo returned no crumb for the quote requests.");
        }

        _crumb = crumb;
        return crumb;
    }

    // The module object of a quoteSummary result, or an empty object when the result lacks it.
    private static JsonElement Module(JsonElement result, string name) =>
        result.TryGetProperty(name, out var module) && module.ValueKind == JsonValueKind.Object
            ? module
            : EmptyObject;

    private static readonly JsonElement EmptyObject = JsonDocument.Parse("{}").RootElement;

    // Yahoo sends most figures as {"raw": 1.5, "fmt": "1.50"}; a plain number is taken as it is.
    private static decimal? Raw(JsonElement module, string property)
    {
        if (!module.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("raw", out var raw))
        {
            value = raw;
        }

        // Yahoo sends some figures as 32-bit floats, e.g. 0.66000004, so they are rounded to six decimals.
        return value.ValueKind == JsonValueKind.Number ? Math.Round(value.GetDecimal(), 6) : null;
    }

    private static string? Text(JsonElement module, string property) =>
        module.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // A fraction (0.041) becomes a percentage (4.1), in decimal so that no binary rounding creeps in.
    private static decimal? Percent(decimal? fraction) =>
        fraction is { } value ? value * 100m : null;

    // The stock file is semicolon-separated and one company per line, so those characters are not kept in a text.
    private static string Clean(string text) =>
        text.Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ').Trim();
}
