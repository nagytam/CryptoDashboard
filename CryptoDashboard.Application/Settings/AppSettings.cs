using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Settings;

/// <summary>
/// The user's settings. The presentation layer stores them in the browser; this type only defines their shape,
/// their defaults and how a stored or edited value is cleaned up.
/// </summary>
public sealed record AppSettings(IReadOnlyList<string> Coins, IReadOnlyList<string> DataSources)
{
    /// <summary>The settings a browser starts with: BTC, ETH and SOL, from Yahoo Finance (history) and Binance (live).</summary>
    public static AppSettings Defaults { get; } = new(
        DisplayedCoins.DefaultSymbols,
        [PriceSources.YahooFinance.Name, .. RealtimeSources.DefaultNames]);

    /// <summary>
    /// Returns a valid copy of the given settings. Coin symbols are trimmed, upper-cased, without duplicates or blanks.
    /// Data sources must be known ones, without duplicates. The daily history sources and the live sources are both
    /// known here. An empty selection is not allowed, because a page without coins has nothing to show and a price feed
    /// without a source has nothing to stream, so each falls back to its default.
    /// </summary>
    public static AppSettings Normalize(IEnumerable<string>? coins, IEnumerable<string>? dataSources = null)
    {
        var cleanCoins = (coins ?? [])
            .Where(symbol => !string.IsNullOrWhiteSpace(symbol))
            .Select(symbol => symbol.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var knownSources = PriceSources.All.Select(source => source.Name)
            .Concat(RealtimeSources.All.Select(source => source.Name))
            .ToHashSet(StringComparer.Ordinal);
        var cleanSources = (dataSources ?? [])
            .Where(name => knownSources.Contains(name))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return new AppSettings(
            cleanCoins.Count == 0 ? Defaults.Coins : cleanCoins,
            cleanSources.Count == 0 ? Defaults.DataSources : cleanSources);
    }
}
