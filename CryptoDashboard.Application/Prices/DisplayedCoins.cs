using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>
/// The coins the pages show by default. Every coin still has its price history, so the assistant and the
/// coin pages can reach the others, but the dashboard and the simulator list only these.
/// </summary>
public static class DisplayedCoins
{
    public static readonly IReadOnlyList<string> DefaultSymbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT"];

    /// <summary>The default coins that have at least one candle, in the order the history lists them.</summary>
    public static IReadOnlyList<CoinHistory> Default(IEnumerable<CoinHistory> coins) =>
        coins.Where(coin => coin.Latest is not null && DefaultSymbols.Contains(coin.Symbol)).ToList();
}
