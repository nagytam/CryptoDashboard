namespace CryptoDashboard.Domain.Prices;

/// <summary>An exchange whose public WebSocket streams live ticks. The name is also the key the settings store.</summary>
public sealed record RealtimeSource(string Name, string Url);

/// <summary>The realtime data sources the application knows about.</summary>
public static class RealtimeSources
{
    public static readonly RealtimeSource Binance = new("Binance", "https://www.binance.com/");
    public static readonly RealtimeSource Coinbase = new("Coinbase", "https://www.coinbase.com/");
    public static readonly RealtimeSource Kraken = new("Kraken", "https://www.kraken.com/");

    public static readonly IReadOnlyList<RealtimeSource> All = [Binance, Coinbase, Kraken];

    /// <summary>The selection a user starts with: Binance alone.</summary>
    public static readonly IReadOnlyList<string> DefaultNames = [Binance.Name];
}
