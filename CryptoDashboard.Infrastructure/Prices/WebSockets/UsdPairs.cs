namespace CryptoDashboard.Infrastructure.Prices.WebSockets;

/// <summary>
/// Maps the application's symbols ("BTCUSDT") to the base asset ("BTC") and back. The exchange feeds that quote
/// in US dollars use the base asset with their own separator, e.g. "BTC-USD" or "BTC/USD".
/// </summary>
public static class UsdPairs
{
    private const string Quote = "USDT";

    public static string BaseAsset(string symbol) =>
        (symbol.EndsWith(Quote, StringComparison.OrdinalIgnoreCase) ? symbol[..^Quote.Length] : symbol).ToUpperInvariant();

    public static string Symbol(string baseAsset) => baseAsset + Quote;
}
