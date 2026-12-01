namespace CryptoDashboard.Domain.Prices;

/// <summary>
/// An exchange whose public WebSocket streams live ticks. The name is also the key the settings store.
/// <paramref name="Quote"/> is the currency the feed prices in: "USDT" for Binance, "USD" for the feeds that quote dollars.
/// </summary>
public sealed record RealtimeSource(string Name, string Url, string Quote);

/// <summary>The realtime data sources the application knows about.</summary>
public static class RealtimeSources
{
    public static readonly RealtimeSource Binance = new("Binance", "https://www.binance.com/", "USDT");
    public static readonly RealtimeSource Coinbase = new("Coinbase", "https://www.coinbase.com/", "USD");
    public static readonly RealtimeSource Kraken = new("Kraken", "https://www.kraken.com/", "USD");

    public static readonly IReadOnlyList<RealtimeSource> All = [Binance, Coinbase, Kraken];
}
