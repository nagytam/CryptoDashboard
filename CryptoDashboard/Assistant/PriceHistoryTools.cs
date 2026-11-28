using System.Globalization;
using System.Text;
using System.Text.Json;
using CryptoDashboard.Models;
using CryptoDashboard.Services;

namespace CryptoDashboard.Assistant;

/// <summary>Lookup and wording shared by the price tools.</summary>
internal static class PriceTools
{
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>Finds a coin by its pair ("BTCUSDT") or its symbol ("BTC"), ignoring case.</summary>
    public static CoinHistory? Find(PriceHistoryService prices, string? symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol))
        {
            return null;
        }

        var wanted = symbol.Trim().ToUpperInvariant();
        return prices.Coins.FirstOrDefault(coin =>
            coin.Symbol == wanted || PriceFormatting.CoinSymbol(coin.Symbol) == wanted);
    }

    public static string KnownCoins(PriceHistoryService prices) =>
        string.Join(", ", prices.Coins.Select(coin => PriceFormatting.CoinSymbol(coin.Symbol)));

    public static string UnknownCoin(PriceHistoryService prices, string? symbol) =>
        string.IsNullOrWhiteSpace(symbol)
            ? $"No coin was given. Available coins: {KnownCoins(prices)}."
            : $"There is no price history for '{symbol}'. Available coins: {KnownCoins(prices)}.";

    public static bool TryParseDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public static string Date(DateOnly value) => value.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static string Usd(decimal value) => "$" + PriceFormatting.Price(value);

    public static string Percent(decimal? value) => PriceFormatting.Percent(value);
}

/// <summary>Lists every coin with its latest close.</summary>
public sealed class ListCoinsTool(PriceHistoryService prices) : IAiTool
{
    public string Name => "list_coins";

    public string Description =>
        "Lists the cryptocurrencies that have daily price history, with the latest closing price of each. " +
        "Call this to find out which coins can be asked about.";

    public IReadOnlyList<AiToolParameter> Parameters => [];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var lines = prices.Coins.Select(coin => coin.Latest is { } latest
            ? $"{PriceFormatting.CoinSymbol(coin.Symbol)} ({coin.Name}): latest close {PriceTools.Usd(latest.Close)} on {PriceTools.Date(latest.Date)}"
            : $"{PriceFormatting.CoinSymbol(coin.Symbol)} ({coin.Name}): no candles");

        return Task.FromResult(string.Join(Environment.NewLine, lines));
    }
}

/// <summary>The most recent daily candle of one coin, with its recent changes.</summary>
public sealed class GetLatestPriceTool(PriceHistoryService prices) : IAiTool
{
    public string Name => "get_latest_price";

    public string Description =>
        "Gets the latest daily candle for one coin: open, high, low, close and volume in USD, plus the " +
        "percentage change over the last 1, 7 and 30 days. Use it for questions about the current price.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("symbol", "string", "Coin symbol such as BTC, ETH, SOL, XRP, ADA or DOGE."),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var symbol = ToolArguments.GetString(arguments, "symbol");
        var coin = PriceTools.Find(prices, symbol);
        if (coin?.Latest is not { } latest)
        {
            return Task.FromResult(PriceTools.UnknownCoin(prices, symbol));
        }

        var text = new StringBuilder()
            .Append($"{coin.Name} ({PriceFormatting.CoinSymbol(coin.Symbol)}), daily candle of {PriceTools.Date(latest.Date)}: ")
            .Append($"open {PriceTools.Usd(latest.Open)}, high {PriceTools.Usd(latest.High)}, low {PriceTools.Usd(latest.Low)}, ")
            .Append($"close {PriceTools.Usd(latest.Close)}, volume {PriceFormatting.Volume(latest.Volume)}. ")
            .Append($"Change over 1 day: {PriceTools.Percent(coin.ChangePercent(1))}, ")
            .Append($"7 days: {PriceTools.Percent(coin.ChangePercent(7))}, ")
            .Append($"30 days: {PriceTools.Percent(coin.ChangePercent(30))}.")
            .ToString();

        return Task.FromResult(text);
    }
}

/// <summary>The percentage change of one coin over the last N daily candles.</summary>
public sealed class GetPriceChangeTool(PriceHistoryService prices) : IAiTool
{
    public string Name => "get_price_change";

    public string Description =>
        "Gets how much one coin's closing price changed over the last N days, as a percentage, with the " +
        "start and end prices. Use it for questions such as 'how much did X gain this month'.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("symbol", "string", "Coin symbol such as BTC, ETH, SOL, XRP, ADA or DOGE."),
        new("days", "integer", "How many days back to measure from the latest candle, at least 1."),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var symbol = ToolArguments.GetString(arguments, "symbol");
        var coin = PriceTools.Find(prices, symbol);
        if (coin is null)
        {
            return Task.FromResult(PriceTools.UnknownCoin(prices, symbol));
        }

        var days = ToolArguments.GetInt(arguments, "days");
        if (days is null or < 1)
        {
            return Task.FromResult("The 'days' argument must be a whole number of at least 1.");
        }

        if (coin.Candles.Count <= days || coin.Latest is not { } latest)
        {
            return Task.FromResult(
                $"Not enough history for {coin.Name} to measure {days} days. It has {coin.Candles.Count} daily candles.");
        }

        var start = coin.Candles[^(days.Value + 1)];
        return Task.FromResult(
            $"{coin.Name} ({PriceFormatting.CoinSymbol(coin.Symbol)}) changed {PriceTools.Percent(coin.ChangePercent(days.Value))} " +
            $"over {days} days: from {PriceTools.Usd(start.Close)} on {PriceTools.Date(start.Date)} " +
            $"to {PriceTools.Usd(latest.Close)} on {PriceTools.Date(latest.Date)}.");
    }
}

/// <summary>Statistics for one coin between two dates, inclusive: the best and worst days and the overall move.</summary>
public sealed class GetPriceRangeTool(PriceHistoryService prices) : IAiTool
{
    public string Name => "get_price_range";

    public string Description =>
        "Summarises one coin's prices between two dates (inclusive): the first and last close, the change " +
        "over the period, the highest high and lowest low with their dates, and the average close. Use it " +
        "for questions about a period, such as the highest price in 2024 or the worst month.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("symbol", "string", "Coin symbol such as BTC, ETH, SOL, XRP, ADA or DOGE."),
        new("start_date", "string", "First day of the period in yyyy-MM-dd format."),
        new("end_date", "string", "Last day of the period in yyyy-MM-dd format."),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var symbol = ToolArguments.GetString(arguments, "symbol");
        var coin = PriceTools.Find(prices, symbol);
        if (coin is null)
        {
            return Task.FromResult(PriceTools.UnknownCoin(prices, symbol));
        }

        var startText = ToolArguments.GetString(arguments, "start_date");
        var endText = ToolArguments.GetString(arguments, "end_date");
        if (!PriceTools.TryParseDate(startText, out var start) || !PriceTools.TryParseDate(endText, out var end))
        {
            return Task.FromResult("Both 'start_date' and 'end_date' must be dates in yyyy-MM-dd format.");
        }

        if (end < start)
        {
            return Task.FromResult("'end_date' is before 'start_date'.");
        }

        var candles = coin.Candles.Where(candle => candle.Date >= start && candle.Date <= end).ToList();
        if (candles.Count == 0)
        {
            return Task.FromResult(
                $"No {coin.Name} candles between {PriceTools.Date(start)} and {PriceTools.Date(end)}. " +
                $"The history covers {PriceTools.Date(coin.Candles[0].Date)} to {PriceTools.Date(coin.Candles[^1].Date)}.");
        }

        var first = candles[0];
        var last = candles[^1];
        var highest = candles.MaxBy(candle => candle.High)!;
        var lowest = candles.MinBy(candle => candle.Low)!;
        var average = candles.Average(candle => candle.Close);
        var change = first.Close == 0 ? (decimal?)null : (last.Close - first.Close) / first.Close * 100m;

        return Task.FromResult(
            $"{coin.Name} ({PriceFormatting.CoinSymbol(coin.Symbol)}), {PriceTools.Date(first.Date)} to {PriceTools.Date(last.Date)} " +
            $"({candles.Count} daily candles): first close {PriceTools.Usd(first.Close)}, last close {PriceTools.Usd(last.Close)}, " +
            $"change {PriceTools.Percent(change)}. Highest high {PriceTools.Usd(highest.High)} on {PriceTools.Date(highest.Date)}. " +
            $"Lowest low {PriceTools.Usd(lowest.Low)} on {PriceTools.Date(lowest.Date)}. " +
            $"Average close {PriceTools.Usd(average)}.");
    }
}
