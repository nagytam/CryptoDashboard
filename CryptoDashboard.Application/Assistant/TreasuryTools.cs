using System.Text.Json;
using CryptoDashboard.Application.Treasuries;
using CryptoDashboard.Domain.Treasuries;

namespace CryptoDashboard.Application.Assistant;

/// <summary>The companies that hold bitcoin: their holdings, value, market capitalization and mNAV.</summary>
public sealed class GetBitcoinTreasuryCompaniesTool(IBitcoinTreasuryCompanies companies) : IAiTool
{
    public string Name => "get_bitcoin_treasury_companies";

    public string Description =>
        "Gets the companies that hold bitcoin: their bitcoin holdings, the value of those, the share of the supply, " +
        "the market capitalization and the mNAV (market value divided by the value of the bitcoin held), largest holding first. " +
        "Give a company name or ticker to narrow the answer.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("company", "string", "Company name or ticker, for example Strategy or MSTR. Leave out for all companies.", Required: false),
        new("limit", "integer", "How many companies to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var latest = BitcoinTreasuryMetrics.Latest(companies.History);
        if (latest.Count == 0)
        {
            return Task.FromResult(FeedText.NoData("bitcoin treasury company"));
        }

        var company = FeedText.Text(arguments, "company");
        var matching = latest
            .Where(row => company is null
                || row.Name.Contains(company, StringComparison.OrdinalIgnoreCase)
                || row.Symbol.StartsWith(company, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matching.Count == 0)
        {
            return Task.FromResult($"There is no bitcoin treasury company matching '{company}'.");
        }

        var rows = matching.Select(row =>
            $"{row.Name} ({row.Symbol}, {row.Country}): {FeedText.Number(row.Holdings)} BTC, " +
            $"{(row.SupplyShare is { } share ? $"{FeedText.Number(share, "0.00")}% of supply" : "supply share unknown")}, " +
            $"value {FeedText.CompactUsd(row.CurrentValueUsd)}, " +
            $"market cap {FeedText.CompactUsd(row.MarketCapUsd)}, " +
            $"mNAV {FeedText.Number(row.MarketToNav, "0.00")}, " +
            $"as of {PriceTools.Date(row.Date)}.")
            .ToList();

        return Task.FromResult(FeedText.Rows(rows, FeedText.Limit(arguments), "companies"));
    }
}
