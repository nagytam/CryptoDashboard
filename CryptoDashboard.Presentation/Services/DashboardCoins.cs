namespace CryptoDashboard.Services;

/// <summary>
/// The coins shown on the home page. It starts with BTC, ETH and SOL; the user adds and removes the others.
/// The selection lasts as long as the application runs.
/// </summary>
public sealed class DashboardCoins
{
    /// <summary>The symbols the dashboard starts with, as in the price history (for example "BTCUSDT").</summary>
    public static readonly IReadOnlyList<string> DefaultSymbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT"];

    private readonly List<string> _symbols = [.. DefaultSymbols];

    public IReadOnlyList<string> Symbols => _symbols;

    public bool Contains(string symbol) =>
        _symbols.Any(s => string.Equals(s, symbol, StringComparison.OrdinalIgnoreCase));

    /// <summary>Adds the coin at the end of the dashboard. A coin that is already shown is not added twice.</summary>
    public void Add(string symbol)
    {
        if (!Contains(symbol))
        {
            _symbols.Add(symbol);
        }
    }

    public void Remove(string symbol) =>
        _symbols.RemoveAll(s => string.Equals(s, symbol, StringComparison.OrdinalIgnoreCase));
}
