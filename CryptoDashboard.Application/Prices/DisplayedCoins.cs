using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>
/// The coins the pages show. Every coin still has its price history, so the assistant and the coin pages can
/// reach the others, but the dashboard and the simulator list only the selected ones.
/// </summary>
public static class DisplayedCoins
{
    /// <summary>The selection a user starts with, and returns to when the settings are reset.</summary>
    public static readonly IReadOnlyList<string> DefaultSymbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT"];

    /// <summary>The default coins that have at least one candle, in the order the history lists them.</summary>
    public static IReadOnlyList<CoinHistory> Default(IEnumerable<CoinHistory> coins) =>
        Selected(coins, DefaultSymbols);

    /// <summary>The selected coins that have at least one candle, in the order the history lists them.</summary>
    public static IReadOnlyList<CoinHistory> Selected(IEnumerable<CoinHistory> coins, IEnumerable<string> symbols)
    {
        var wanted = symbols.ToHashSet(StringComparer.Ordinal);
        return coins.Where(coin => coin.Latest is not null && wanted.Contains(coin.Symbol)).ToList();
    }
}
