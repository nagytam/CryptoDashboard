using System.Net.WebSockets;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Prices.WebSockets;

namespace CryptoDashboard.Infrastructure.Prices.Kraken;

/// <summary>
/// Adapter: streams the ticker channel of Kraken's public WebSocket v2. Each pair is subscribed on its own, so a
/// coin that Kraken does not list does not stop the others.
/// </summary>
public sealed class KrakenRealtimeFeed : WebSocketRealtimeFeed
{
    public static readonly Uri DefaultUri = new("wss://ws.kraken.com/v2");

    private readonly Uri _uri;

    public KrakenRealtimeFeed(Uri? uri = null)
    {
        _uri = uri ?? DefaultUri;
    }

    public override string SourceName => RealtimeSources.Kraken.Name;

    protected override Uri CreateUri(IReadOnlyList<string> symbols) => _uri;

    protected override async Task SubscribeAsync(ClientWebSocket socket, IReadOnlyList<string> symbols, CancellationToken cancellationToken)
    {
        foreach (var symbol in symbols)
        {
            var pair = KrakenTickerParser.Pair(symbol);
            await SendTextAsync(socket, $"{{\"method\":\"subscribe\",\"params\":{{\"channel\":\"ticker\",\"symbol\":[\"{pair}\"]}}}}", cancellationToken);
        }
    }

    protected override LiveTick? Parse(string message) => KrakenTickerParser.Parse(message);
}
