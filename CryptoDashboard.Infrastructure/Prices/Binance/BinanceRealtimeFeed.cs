using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Prices.WebSockets;

namespace CryptoDashboard.Infrastructure.Prices.Binance;

/// <summary>Adapter: streams 24-hour ticker updates from Binance's public combined market-data WebSocket.</summary>
public sealed class BinanceRealtimeFeed : WebSocketRealtimeFeed
{
    public static readonly Uri DefaultBaseUri = new("wss://stream.binance.com:9443");

    private readonly Uri _baseUri;

    public BinanceRealtimeFeed(Uri? baseUri = null)
    {
        _baseUri = baseUri ?? DefaultBaseUri;
    }

    public override string SourceName => RealtimeSources.Binance.Name;

    protected override Uri CreateUri(IReadOnlyList<string> symbols) => CombinedStreamUri(symbols);

    protected override LiveTick? Parse(string message) => BinanceTickerParser.Parse(message);

    /// <summary>One connection to the combined stream, e.g. wss://…/stream?streams=btcusdt@ticker/ethusdt@ticker.</summary>
    internal Uri CombinedStreamUri(IEnumerable<string> symbols)
    {
        var streams = string.Join('/', symbols.Select(symbol => symbol.ToLowerInvariant() + "@ticker"));
        return new Uri(_baseUri, "/stream?streams=" + streams);
    }
}
