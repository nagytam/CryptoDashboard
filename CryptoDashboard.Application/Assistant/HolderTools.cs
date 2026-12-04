using System.Text.Json;
using CryptoDashboard.Application.Holders;
using CryptoDashboard.Application.Institutions;

namespace CryptoDashboard.Application.Assistant;

/// <summary>The account holding the largest balance of each coin.</summary>
public sealed class GetLargestHoldersTool(ILargestHolders holders) : IAiTool
{
    public string Name => "get_largest_holders";

    public string Description =>
        "Gets the account holding the largest balance of each coin (for example the largest ETH wallet), with its label, " +
        "its source and its date. Give a coin symbol to narrow the answer.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("symbol", "string", "Coin symbol such as XRP or ETH. Leave out for all coins.", Required: false),
        new("limit", "integer", "How many holders to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var all = holders.Holders;
        if (all.Count == 0)
        {
            return Task.FromResult(FeedText.NoData("largest holder"));
        }

        var symbol = FeedText.Text(arguments, "symbol");
        var matching = all
            .Where(holder => symbol is null || holder.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matching.Count == 0)
        {
            var coins = string.Join(", ", all.Select(holder => holder.Symbol).Distinct());
            return Task.FromResult($"There is no largest holder data for '{symbol}'. Coins with data: {coins}.");
        }

        var rows = matching.Select(holder =>
            $"{holder.Symbol}: {FeedText.Number(holder.Balance)} coins at {holder.Address}, " +
            $"{(holder.Label is null ? "no label" : $"label {holder.Label}")}" +
            $"{(holder.IsContract ? ", a smart contract" : "")}, from {holder.Source} on {PriceTools.Date(holder.AsOf)}.")
            .ToList();

        return Task.FromResult(FeedText.Rows(rows, FeedText.Limit(arguments), "holders"));
    }
}

/// <summary>The crypto holdings of companies and ETFs, as their own reports state them.</summary>
public sealed class GetInstitutionalHoldersTool(IInstitutionalHolders holders) : IAiTool
{
    public string Name => "get_institutional_holders";

    public string Description =>
        "Gets the crypto holdings of companies and ETFs as their own reports state them, largest first within each coin. " +
        "Give a coin symbol to narrow the answer.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("coin", "string", "Coin symbol such as BTC or ETH. Leave out for all coins.", Required: false),
        new("limit", "integer", "How many holdings to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var all = holders.Holders;
        if (all.Count == 0)
        {
            return Task.FromResult(FeedText.NoData("institutional holding"));
        }

        var coin = FeedText.Text(arguments, "coin");
        var matching = all
            .Where(holder => coin is null || holder.Coin.Equals(coin, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matching.Count == 0)
        {
            var coins = string.Join(", ", all.Select(holder => holder.Coin).Distinct());
            return Task.FromResult($"There are no institutional holdings of '{coin}'. Coins with holdings: {coins}.");
        }

        var rows = matching.Select(holder =>
            $"{holder.Name} ({holder.Type}) holds {FeedText.Number(holder.Amount)} {holder.Coin}, as of {PriceTools.Date(holder.AsOf)}.")
            .ToList();

        return Task.FromResult(FeedText.Rows(rows, FeedText.Limit(arguments), "holdings"));
    }
}
