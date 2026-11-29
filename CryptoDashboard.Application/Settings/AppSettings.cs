using CryptoDashboard.Application.Prices;

namespace CryptoDashboard.Application.Settings;

/// <summary>
/// The user's settings. The presentation layer stores them in the browser; this type only defines their shape,
/// their defaults and how a stored or edited value is cleaned up.
/// </summary>
public sealed record AppSettings(IReadOnlyList<string> Coins)
{
    /// <summary>The settings a browser starts with: BTC, ETH and SOL.</summary>
    public static AppSettings Defaults { get; } = new(DisplayedCoins.DefaultSymbols);

    /// <summary>
    /// Returns a valid copy of the given coin symbols: trimmed, upper-cased, without duplicates or blanks.
    /// An empty selection is not allowed, because a page without coins has nothing to show, so it falls back to the defaults.
    /// </summary>
    public static AppSettings Normalize(IEnumerable<string>? coins)
    {
        var cleaned = (coins ?? [])
            .Where(symbol => !string.IsNullOrWhiteSpace(symbol))
            .Select(symbol => symbol.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return cleaned.Count == 0 ? Defaults : new AppSettings(cleaned);
    }
}
