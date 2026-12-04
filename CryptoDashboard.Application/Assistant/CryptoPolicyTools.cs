using System.Text.Json;
using CryptoDashboard.Application.Banks;
using CryptoDashboard.Application.Pillar3a;
using CryptoDashboard.Application.Regulation;
using CryptoDashboard.Domain.Banks;
using CryptoDashboard.Domain.Pillar3a;
using CryptoDashboard.Domain.Regulation;

namespace CryptoDashboard.Application.Assistant;

/// <summary>How each country treats crypto assets, from the regulation survey.</summary>
public sealed class GetCryptoRegulationTool(ICryptoRegulationSurvey survey) : IAiTool
{
    public string Name => "get_crypto_regulation";

    public string Description =>
        "Gets how countries regulate crypto assets: Regulated, Unregulated, Restricted or Prohibited, with a short note. " +
        "Give a country or a status to narrow the answer.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("country", "string", "Country name or ISO alpha-3 code, such as Japan or JPN. Leave out for all.", Required: false),
        new("status", "string", "Only this status: Regulated, Unregulated, Restricted or Prohibited.", Required: false),
        new("limit", "integer", "How many countries to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var result = FeedText.FirstFrom(RegulationSources.All, source => survey.For(source.Name));
        if (result is null)
        {
            return Task.FromResult(FeedText.NoData("crypto regulation"));
        }

        var statusText = FeedText.Text(arguments, "status");
        RegulationStatus? status = null;
        if (statusText is not null)
        {
            if (!Enum.TryParse<RegulationStatus>(statusText, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            {
                return Task.FromResult($"'status' must be one of: {string.Join(", ", Enum.GetNames<RegulationStatus>())}.");
            }

            status = parsed;
        }

        var country = FeedText.Text(arguments, "country");
        var counts = result.Countries.GroupBy(entry => entry.Status).OrderBy(group => group.Key)
            .Select(group => $"{group.Key} {group.Count()}");
        var header = $"{result.SourceName} as of {PriceTools.Date(result.AsOf)}: {result.Countries.Count} countries. " +
                     $"By status: {string.Join(", ", counts)}.";

        var rows = result.Countries
            .Where(entry => (status is null || entry.Status == status) && FeedText.Matches(country, entry.Code, entry.Name))
            .Select(entry => $"{entry.Name} ({entry.Code}): {entry.Status}. {FeedText.Shorten(entry.Hint, 160)}")
            .ToList();

        return Task.FromResult(rows.Count == 0
            ? $"{header}{Environment.NewLine}No country matches the filter."
            : $"{header}{Environment.NewLine}{FeedText.Rows(rows, FeedText.Limit(arguments), "countries")}");
    }
}

/// <summary>The crypto policy of the largest banks, from the top banks list.</summary>
public sealed class GetBankCryptoPoliciesTool(IBankCryptoPolicies policies) : IAiTool
{
    public string Name => "get_bank_crypto_policies";

    public string Description =>
        "Gets the crypto policy of the largest banks by total assets: whether each offers crypto services " +
        "(Active, Limited, Exploring, Restricted or NotVerified) and a short summary. Give a stance or a country to narrow it.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("stance", "string", "Only this stance: Active, Limited, Exploring, Restricted or NotVerified.", Required: false),
        new("country", "string", "Bank's home country name or ISO alpha-3 code, such as Japan or JPN.", Required: false),
        new("limit", "integer", "How many banks to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var list = FeedText.FirstFrom(BankCryptoPolicySources.All, source => policies.For(source.Name));
        if (list is null)
        {
            return Task.FromResult(FeedText.NoData("bank crypto policy"));
        }

        var stanceText = FeedText.Text(arguments, "stance");
        BankCryptoStance? stance = null;
        if (stanceText is not null)
        {
            if (!Enum.TryParse<BankCryptoStance>(stanceText, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            {
                return Task.FromResult($"'stance' must be one of: {string.Join(", ", Enum.GetNames<BankCryptoStance>())}.");
            }

            stance = parsed;
        }

        var country = FeedText.Text(arguments, "country");
        var counts = list.Banks.GroupBy(bank => bank.Stance).OrderBy(group => group.Key)
            .Select(group => $"{group.Key} {group.Count()}");
        var header = $"{list.SourceName} as of {PriceTools.Date(list.AsOf)}: {list.Banks.Count} banks. " +
                     $"By stance: {string.Join(", ", counts)}.";

        var rows = list.Banks
            .Where(bank => (stance is null || bank.Stance == stance) && FeedText.Matches(country, bank.Code, bank.Country))
            .Select(bank => $"{(bank.Rank is int rank ? $"#{rank}" : "unranked")} {bank.Name} ({bank.Country}), assets ${FeedText.Number(bank.TotalAssetsUsdBn, "#,##0.#")} billion, " +
                            $"{bank.Stance}: {FeedText.Shorten(bank.Summary, 160)}")
            .ToList();

        return Task.FromResult(rows.Count == 0
            ? $"{header}{Environment.NewLine}No bank matches the filter."
            : $"{header}{Environment.NewLine}{FeedText.Rows(rows, FeedText.Limit(arguments), "banks")}");
    }
}

/// <summary>The Säule 3a savings account rates of the providers, highest first.</summary>
public sealed class GetPillar3aRatesTool(IPillar3aAccounts accounts) : IAiTool
{
    public string Name => "get_pillar3a_rates";

    public string Description =>
        "Gets the Säule 3a (Swiss pension pillar 3a) account interest rates of the providers, highest first. " +
        "Give a provider name to narrow the answer.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("provider", "string", "Part of the provider name, such as a bank name. Leave out for all.", Required: false),
        new("limit", "integer", "How many providers to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var rates = FeedText.FirstFrom(Pillar3aSources.All, source => accounts.For(source.Name));
        if (rates is null)
        {
            return Task.FromResult(FeedText.NoData("Säule 3a rate"));
        }

        var provider = FeedText.Text(arguments, "provider");
        var rows = rates.Offers
            .Where(offer => provider is null || offer.Provider.Contains(provider, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(offer => offer.RatePercent)
            .Select(offer => $"{offer.Provider}: {FeedText.Number(offer.RatePercent, "0.00")}%")
            .ToList();

        var header = $"Säule 3a account rates from {rates.Source} as of {PriceTools.Date(rates.AsOf)}: {rates.Offers.Count} offers, highest rate first.";
        return Task.FromResult(rows.Count == 0
            ? $"{header}{Environment.NewLine}No provider matches '{provider}'."
            : $"{header}{Environment.NewLine}{FeedText.Rows(rows, FeedText.Limit(arguments), "offers")}");
    }
}
