using System.Net.WebSockets;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Prices.WebSockets;

namespace CryptoDashboard.Infrastructure.Prices.Coinbase;

/// <summary>
/// Adapter: streams the ticker channel of Coinbase's public Exchange WebSocket. Each product is subscribed on its
/// own, so a coin that Coinbase does not list does not stop the others.
/// </summary>
public sealed class CoinbaseRealtimeFeed : WebSocketRealtimeFeed
{
    public static readonly Uri DefaultUri = new("wss://ws-feed.exchange.coinbase.com");

    private readonly Uri _uri;

    public CoinbaseRealtimeFeed(Uri? uri = null)
    {
        _uri = uri ?? DefaultUri;
    }

    public override string SourceName => RealtimeSources.Coinbase.Name;

    protected override Uri CreateUri(IReadOnlyList<string> symbols) => _uri;

    protected override async Task SubscribeAsync(ClientWebSocket socket, IReadOnlyList<string> symbols, CancellationToken cancellationToken)
    {
        foreach (var symbol in symbols)
        {
            var productId = CoinbaseTickerParser.ProductId(symbol);
            await SendTextAsync(socket, $"{{\"type\":\"subscribe\",\"product_ids\":[\"{productId}\"],\"channels\":[\"ticker\"]}}", cancellationToken);
        }
    }

    protected override LiveTick? Parse(string message) => CoinbaseTickerParser.Parse(message);
}
