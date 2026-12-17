using System.Text.Json;
using CryptoUpdater.Market;

namespace CryptoUpdater;

/// <summary>
/// The companies that hold bitcoin, in treasuries/BitcoinTreasuryCompanies.txt.gz: one row per company and UTC day. The holdings
/// are taken from CoinGecko's public treasury list at the first run of the day and kept for that day, so the file changes once a
/// day rather than with every hourly price move. The stock figures from Yahoo Finance are asked for once per company and day,
/// and a company Yahoo cannot quote is retried on the next run; it keeps its holdings row and is logged, which does not fail the run. Rows:
/// <code>
/// Date;Symbol;Name;Country;Holdings;EntryValueUsd;CurrentValueUsd;SupplyShare;Exchange;Currency;PriceUsd;MarketCapUsd;SharesOutstanding;High52WeekUsd;Low52WeekUsd;ChangePercent
/// </code>
/// The money figures are in US dollars. A currency without a rate in <see cref="FxRates"/> leaves its USD figures empty.
/// </summary>
internal sealed class BitcoinTreasuryUpdater(string path, string fxDirectory, YahooQuoteClient quotes, HttpClient http)
{
    public const string Header = "Date;Symbol;Name;Country;Holdings;EntryValueUsd;CurrentValueUsd;SupplyShare;Exchange;Currency;PriceUsd;MarketCapUsd;SharesOutstanding;High52WeekUsd;Low52WeekUsd;ChangePercent";

    internal const int Columns = 16;
    private const int CurrencyColumn = 9;
    private const string CompaniesUrl = "https://api.coingecko.com/api/v3/companies/public_treasury/bitcoin";

    // Yahoo is polite: a short pause after each quote request.
    private const int DelayBetweenQuotesMilliseconds = 500;

    /// <summary>Returns whether the file changed. A failure of the company list throws; a company Yahoo cannot quote is only logged.</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(DateOnly today)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var table = new TableFile(path, Header, keyColumns: 2, Columns);
        table.Load();
        var rates = FxRates.Load(fxDirectory);

        using var document = await MarketHttp.GetJsonAsync(http, CompaniesUrl);
        var companies = Companies(document.RootElement);
        var day = TableFile.Cell(today);
        foreach (var company in companies)
        {
            // The holdings of a company are taken once a day; a later run of the day only fills in the stock figures.
            var holdingsTaken = table.Any(cells => cells[0] == day && cells[1] == company.Symbol);
            YahooMarketData? quote = null;
            if (!table.Any(cells => cells[0] == day && cells[1] == company.Symbol && cells[CurrencyColumn].Length > 0))
            {
                try
                {
                    quote = await quotes.FetchMarketDataAsync(YahooSymbol(company.Symbol));
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[treasuries] {company.Symbol} has no Yahoo quote: {ex.Message}");
                }

                await Task.Delay(DelayBetweenQuotesMilliseconds);
            }

            table.Merge(Row(company, today, quote, rates, takeHoldings: !holdingsTaken));
        }

        var changed = await table.SaveAsync();
        Console.WriteLine($"[treasuries] {companies.Count} companies, changed: {changed} -> {path}");
        return (changed, 0);
    }

    /// <summary>The companies of CoinGecko's list. A company without a symbol or a holding figure is skipped.</summary>
    internal static IReadOnlyList<TreasuryCompany> Companies(JsonElement root)
    {
        var result = new List<TreasuryCompany>();
        foreach (var item in root.GetProperty("companies").EnumerateArray())
        {
            var symbol = Text(item, "symbol");
            var holdings = Number(item, "total_holdings");
            if (string.IsNullOrWhiteSpace(symbol) || holdings is null)
            {
                continue;
            }

            result.Add(new TreasuryCompany(
                symbol.Trim(),
                Text(item, "name") ?? symbol,
                Text(item, "country") ?? string.Empty,
                holdings.Value,
                Positive(Number(item, "total_entry_value_usd")),
                Number(item, "total_current_value_usd"),
                Number(item, "percentage_of_total_supply")));
        }

        return result;
    }

    /// <summary>
    /// One row of the file. The holdings cells and the stock cells are empty when they are not taken, so
    /// <see cref="TableFile.Merge"/> keeps the stored ones; the stock cells are also empty without a quote.
    /// </summary>
    internal static string[] Row(TreasuryCompany company, DateOnly day, YahooMarketData? quote, FxRates rates, bool takeHoldings = true)
    {
        var cells = new string[Columns];
        Array.Fill(cells, string.Empty);
        cells[0] = TableFile.Cell(day);
        cells[1] = TableFile.Cell(company.Symbol);
        cells[2] = TableFile.Cell(company.Name);
        cells[3] = TableFile.Cell(company.Country);
        if (takeHoldings)
        {
            cells[4] = TableFile.Cell(company.Holdings);
            cells[5] = TableFile.Cell(company.EntryValueUsd);
            cells[6] = TableFile.Cell(company.CurrentValueUsd);
            cells[7] = TableFile.Cell(company.SupplyShare);
        }
        if (quote is not null)
        {
            MarketCells(cells, quote, day, rates);
        }

        return cells;
    }

    // The stock cells: the exchange, the currency and the figures, in US dollars where the currency has a rate. Yahoo quotes
    // London in pence (GBp), so those figures are divided by 100 first.
    private static void MarketCells(string[] cells, YahooMarketData quote, DateOnly day, FxRates rates)
    {
        var currency = quote.Currency;
        var scale = 1m;
        if (currency == "GBp")
        {
            currency = "GBP";
            scale = 100m;
        }

        decimal? Scaled(decimal? value) => value is null ? null : value / scale;

        cells[8] = TableFile.Cell(quote.Exchange);
        cells[CurrencyColumn] = TableFile.Cell(currency);
        cells[10] = TableFile.Cell(ToUsd(Scaled(quote.Price), currency, day, rates));
        cells[11] = TableFile.Cell(ToUsd(Scaled(quote.MarketCap), currency, day, rates));
        cells[12] = TableFile.Cell(quote.SharesOutstanding);
        cells[13] = TableFile.Cell(ToUsd(Scaled(quote.High52Week), currency, day, rates));
        cells[14] = TableFile.Cell(ToUsd(Scaled(quote.Low52Week), currency, day, rates));
        cells[15] = TableFile.Cell(quote.ChangePercent);
    }

    /// <summary>An amount in its currency, in US dollars on the day. Null when the currency has no rate, so a figure is never stored in an unknown currency.</summary>
    internal static decimal? ToUsd(decimal? amount, string currency, DateOnly day, FxRates rates) =>
        amount is { } value && rates.Supports(currency)
            ? Math.Round(value * rates.UsdPerUnit(currency, day), 4)
            : null;

    /// <summary>The Yahoo ticker of a CoinGecko symbol: a US listing is written MSTR.US there and MSTR on Yahoo; other exchanges use the same suffixes.</summary>
    internal static string YahooSymbol(string symbol) =>
        symbol.EndsWith(".US", StringComparison.Ordinal) ? symbol[..^3] : symbol;

    private static string? Text(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static decimal? Number(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDecimal() : null;

    private static decimal? Positive(decimal? value) => value is > 0m ? value : null;
}

/// <summary>A company of CoinGecko's public treasury list. The money figures are in US dollars, as CoinGecko gives them.</summary>
internal sealed record TreasuryCompany(
    string Symbol,
    string Name,
    string Country,
    decimal Holdings,
    decimal? EntryValueUsd,
    decimal? CurrentValueUsd,
    decimal? SupplyShare);
