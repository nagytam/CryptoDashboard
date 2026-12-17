using System.Globalization;
using System.Text.Json;
using CryptoDashboard.Domain.Stocks;

namespace CryptoUpdater;

/// <summary>
/// The market figures of a quote, each in the quote's own currency. A London quote is in pence (GBp), not pounds. Figures Yahoo
/// does not have are null.
/// </summary>
internal sealed record YahooMarketData(
    string Name,
    string Exchange,
    string Currency,
    decimal? Price,
    decimal? ChangePercent,
    decimal? MarketCap,
    decimal? SharesOutstanding,
    decimal? High52Week,
    decimal? Low52Week);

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

    private const string MarketModules = "price,summaryDetail,defaultKeyStatistics";

    private string? _crumb;

    /// <summary>
    /// Returns the company with its figures, in US dollars. The rank is 0: the caller ranks the companies. Throws when
    /// Yahoo has no quote for the symbol, or the quote is not in the currency of the symbol (see <see cref="StockUniverse.CurrencyOf"/>).
    /// </summary>
    /// <param name="symbol">The Yahoo ticker, e.g. AAPL, BRK-B or NESN.SW.</param>
    /// <param name="asOf">The day the figures are stored for.</param>
    /// <param name="rates">The rates the money figures are converted with.</param>
    public async Task<StockFundamentals> FetchFundamentalsAsync(string symbol, DateOnly asOf, FxRates rates)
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
        return Parse(symbol, result, asOf, rates);
    }

    /// <summary>
    /// Builds the company from one quoteSummary result, with the money figures in US dollars. Figures Yahoo does not have
    /// stay null. The share price, the market capitalization and the 52-week range are in the quote's currency; the earnings
    /// per share and the financial statements are in the currency Yahoo reports the financials in, which can differ (a
    /// Swiss bank reporting in euros, for example).
    /// </summary>
    public static StockFundamentals Parse(string symbol, JsonElement result, DateOnly asOf, FxRates rates)
    {
        var price = Module(result, "price");
        var summary = Module(result, "summaryDetail");
        var keyStatistics = Module(result, "defaultKeyStatistics");
        var financial = Module(result, "financialData");
        var profile = Module(result, "assetProfile");

        var quoteCurrency = Text(price, "currency") ?? StockUniverse.CurrencyOf(symbol);
        if (quoteCurrency != StockUniverse.CurrencyOf(symbol))
        {
            throw new InvalidOperationException($"{symbol} is quoted in {quoteCurrency}, not in {StockUniverse.CurrencyOf(symbol)}.");
        }

        var financialCurrency = Text(financial, "financialCurrency") ?? quoteCurrency;
        decimal? Quote(decimal? value) => ToUsd(value, quoteCurrency, asOf, rates);
        decimal? Reported(decimal? value) => ToUsd(value, financialCurrency, asOf, rates);

        var employees = Raw(profile, "fullTimeEmployees");
        return new StockFundamentals(
            Rank: 0,
            Symbol: symbol,
            Name: Clean(Text(price, "longName") ?? Text(price, "shortName") ?? symbol),
            Exchange: Clean(Text(price, "fullExchangeName") ?? Text(price, "exchangeName") ?? ""),
            Sector: Clean(Text(profile, "sector") ?? ""),
            Industry: Clean(Text(profile, "industry") ?? ""),
            Employees: employees is { } count ? (long)count : null,
            MarketCap: Quote(Raw(price, "marketCap") ?? Raw(summary, "marketCap")),
            SharesOutstanding: Raw(keyStatistics, "sharesOutstanding"),
            Recommendation: Clean(Text(financial, "recommendationKey") ?? ""),
            AsOf: asOf,
            Valuation: new StockValuation(
                TrailingPe: Raw(summary, "trailingPE"),
                ForwardPe: Raw(summary, "forwardPE"),
                TrailingEps: Reported(Raw(keyStatistics, "trailingEps")),
                ForwardEps: Reported(Raw(keyStatistics, "forwardEps")),
                PriceToBook: Raw(keyStatistics, "priceToBook"),
                DividendYieldPercent: Percent(Raw(summary, "dividendYield")),
                Beta: Raw(summary, "beta") ?? Raw(keyStatistics, "beta"),
                FiftyTwoWeekHigh: Quote(Raw(summary, "fiftyTwoWeekHigh")),
                FiftyTwoWeekLow: Quote(Raw(summary, "fiftyTwoWeekLow")),
                AnalystTargetPrice: Quote(Raw(financial, "targetMeanPrice"))),
            Financials: new StockFinancials(
                Revenue: Reported(Raw(financial, "totalRevenue")),
                RevenueGrowthPercent: Percent(Raw(financial, "revenueGrowth")),
                GrossMarginPercent: Percent(Raw(financial, "grossMargins")),
                OperatingMarginPercent: Percent(Raw(financial, "operatingMargins")),
                ProfitMarginPercent: Percent(Raw(financial, "profitMargins")),
                ReturnOnEquityPercent: Percent(Raw(financial, "returnOnEquity")),
                TotalDebt: Reported(Raw(financial, "totalDebt")),
                TotalCash: Reported(Raw(financial, "totalCash")),
                FreeCashFlow: Reported(Raw(financial, "freeCashflow"))));
    }

    /// <summary>
    /// The share price, market capitalization, shares outstanding and 52-week range of a quote, each in the quote's own currency
    /// (see <see cref="YahooMarketData"/>). Throws when Yahoo has no quote for the symbol.
    /// </summary>
    /// <param name="symbol">The Yahoo ticker, e.g. MSTR, 3350.T or SWC.L.</param>
    public async Task<YahooMarketData> FetchMarketDataAsync(string symbol)
    {
        var crumb = await GetCrumbAsync();
        var url = $"{SummaryUrl}/{Uri.EscapeDataString(symbol)}?modules={MarketModules}&crumb={Uri.EscapeDataString(crumb)}";
        using var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement.GetProperty("quoteSummary");
        if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
        {
            throw new InvalidOperationException($"Yahoo error: {error.GetRawText()}");
        }

        var result = root.GetProperty("result")[0];
        var price = Module(result, "price");
        var summary = Module(result, "summaryDetail");
        var keyStatistics = Module(result, "defaultKeyStatistics");
        var currency = Text(price, "currency") ?? throw new InvalidOperationException($"Yahoo gives no currency for {symbol}.");

        return new YahooMarketData(
            Name: Clean(Text(price, "longName") ?? Text(price, "shortName") ?? symbol),
            Exchange: Clean(Text(price, "fullExchangeName") ?? Text(price, "exchangeName") ?? ""),
            Currency: currency,
            Price: Raw(price, "regularMarketPrice"),
            ChangePercent: Percent(Raw(price, "regularMarketChangePercent")),
            MarketCap: Raw(price, "marketCap") ?? Raw(summary, "marketCap"),
            SharesOutstanding: Raw(keyStatistics, "sharesOutstanding"),
            High52Week: Raw(summary, "fiftyTwoWeekHigh"),
            Low52Week: Raw(summary, "fiftyTwoWeekLow"));
    }

    // A money figure in its currency, converted to US dollars on the day. US dollars are kept as they are. A currency
    // without a rate leaves the figure unknown, rather than stored as dollars or dropping the company from the ranking.
    private static decimal? ToUsd(decimal? value, string currency, DateOnly day, FxRates rates)
    {
        if (value is not { } amount || !rates.Supports(currency))
        {
            return null;
        }

        return currency == "USD" ? amount : Math.Round(amount * rates.UsdPerUnit(currency, day), 4);
    }

    private async Task<string> GetCrumbAsync()
    {
        if (_crumb is not null)
        {
            return _crumb;
        }

        // The cookie comes with this response. Its status is not checked: the answer is a 404 page with the cookie set.
        (await http.GetAsync(CookieUrl)).Dispose();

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
