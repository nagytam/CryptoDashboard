using System.Text.Json;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Assistant;

/// <summary>Converts an amount between two currencies at the exchange rate of a day.</summary>
public sealed class GetExchangeRateTool(IExchangeRateHistory rates) : IAiTool
{
    public string Name => "get_exchange_rate";

    public string Description =>
        "Converts an amount from one currency to another with the historical exchange rate of a day (default: the latest day). " +
        "Use it for questions about exchange rates or currency conversions.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("from", "string", "Currency code to convert from, such as EUR, USD or JPY."),
        new("to", "string", "Currency code to convert to, such as EUR, USD or JPY."),
        new("amount", "number", "Amount in the 'from' currency. Default 1.", Required: false),
        new("date", "string", "Day of the rate in yyyy-MM-dd format. Default the latest day.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var series = rates.Series;
        if (series.Count == 0)
        {
            return Task.FromResult(FeedText.NoData("exchange rate"));
        }

        var currencies = CurrencyConversion.Currencies(series);
        var from = FeedText.Text(arguments, "from")?.ToUpperInvariant();
        var to = FeedText.Text(arguments, "to")?.ToUpperInvariant();
        var known = string.Join(", ", currencies);
        if (from is null || to is null)
        {
            return Task.FromResult($"Give the 'from' and 'to' currency codes. Currencies with rates: {known}.");
        }

        if (new[] { from, to }.FirstOrDefault(code => !currencies.Contains(code)) is { } unknown)
        {
            return Task.FromResult($"There is no rate for '{unknown}'. Currencies with rates: {known}.");
        }

        DateOnly day;
        var dateText = FeedText.Text(arguments, "date");
        if (dateText is null)
        {
            if (CurrencyConversion.LatestDate(series) is not { } latest)
            {
                return Task.FromResult(FeedText.NoData("exchange rate"));
            }

            day = latest;
        }
        else if (!FeedText.TryDate(dateText, out day))
        {
            return Task.FromResult("'date' must be a date in yyyy-MM-dd format.");
        }

        var amount = FeedText.Decimal(arguments, "amount") ?? 1m;
        var converted = CurrencyConversion.ConvertAmount(series, amount, from, to, day);
        return Task.FromResult(converted is null
            ? $"No rate is available to convert {from} to {to} on {PriceTools.Date(day)}."
            : $"{FeedText.Number(amount)} {from} = {FeedText.Number(converted, "#,##0.0000")} {to} on {PriceTools.Date(day)}.");
    }
}

/// <summary>The companies of the stock market page, largest first, with their total value.</summary>
public sealed class ListStocksTool(IStockMarket market) : IAiTool
{
    public string Name => "list_stocks";

    public string Description =>
        "Lists the largest companies of the stock market page by market capitalization, with their latest close, " +
        "and the total market capitalization. Use it to find out which companies can be asked about.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("limit", "integer", "How many companies to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var stocks = market.Stocks;
        if (stocks.Count == 0)
        {
            return Task.FromResult(FeedText.NoData("stock market"));
        }

        var rows = stocks.Select(stock =>
            $"#{stock.Fundamentals.Rank} {stock.Symbol} {stock.Name}: market cap {FeedText.CompactUsd(stock.Fundamentals.MarketCap)}, " +
            $"latest close {(stock.Latest is { } latest ? $"{FeedText.Usd(latest.Close)} on {PriceTools.Date(latest.Date)}" : "n/a")}")
            .ToList();

        var total = StockMarketSummary.TotalMarketCap(stocks);
        return Task.FromResult(
            $"{stocks.Count} companies, total market capitalization {FeedText.CompactUsd(total)}.{Environment.NewLine}" +
            FeedText.Rows(rows, FeedText.Limit(arguments), "companies"));
    }
}

/// <summary>The figures of one company: its profile, price moves, valuation and latest reported year.</summary>
public sealed class GetStockTool(IStockMarket market) : IAiTool
{
    public string Name => "get_stock";

    public string Description =>
        "Gets one company of the stock market page: market capitalization, price moves, valuation ratios, " +
        "the latest reported year's financials and the analyst recommendation. Use it for questions about a company.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("symbol", "string", "Ticker symbol such as AAPL or MSFT, or part of the company name."),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var symbol = FeedText.Text(arguments, "symbol");
        var stocks = market.Stocks;
        var stock = symbol is null
            ? null
            : stocks.FirstOrDefault(candidate =>
                candidate.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase)
                || candidate.Name.Contains(symbol, StringComparison.OrdinalIgnoreCase));

        if (stock is null)
        {
            var companies = string.Join(", ", stocks.Select(candidate => candidate.Symbol));
            return Task.FromResult(symbol is null
                ? $"No company was given. Companies: {companies}."
                : $"There is no stock data for '{symbol}'. Companies: {companies}.");
        }

        var fundamentals = stock.Fundamentals;
        var valuation = fundamentals.Valuation;
        var financials = fundamentals.Financials;
        var price = stock.Latest is { } latest
            ? $"latest close {FeedText.Usd(latest.Close)} on {PriceTools.Date(latest.Date)}, " +
              $"1-day change {PriceTools.Percent(stock.ChangePercent(1))}, 30-day change {PriceTools.Percent(stock.ChangePercent(30))}"
            : "no price";

        return Task.FromResult(string.Join(" ",
            $"{stock.Name} ({stock.Symbol}), rank {fundamentals.Rank} by market cap, {fundamentals.Sector}, {fundamentals.Industry}, listed on {fundamentals.Exchange}.",
            $"Market cap {FeedText.CompactUsd(fundamentals.MarketCap)}, {price}.",
            $"Valuation: trailing P/E {FeedText.Number(valuation.TrailingPe)}, forward P/E {FeedText.Number(valuation.ForwardPe)}, " +
            $"price to book {FeedText.Number(valuation.PriceToBook)}, dividend yield {PriceTools.Percent(valuation.DividendYieldPercent)}, " +
            $"beta {FeedText.Number(valuation.Beta)}, analyst target {FeedText.Usd(valuation.AnalystTargetPrice)}.",
            $"Latest reported year: revenue {FeedText.CompactUsd(financials.Revenue)}, revenue growth {PriceTools.Percent(financials.RevenueGrowthPercent)}, " +
            $"profit margin {PriceTools.Percent(financials.ProfitMarginPercent)}, return on equity {PriceTools.Percent(financials.ReturnOnEquityPercent)}, " +
            $"free cash flow {FeedText.CompactUsd(financials.FreeCashFlow)}.",
            $"Analyst recommendation: {(string.IsNullOrWhiteSpace(fundamentals.Recommendation) ? "n/a" : fundamentals.Recommendation)}."));
    }
}
