using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Infrastructure.Prices.Binance;

/// <summary>
/// Adapter: streams 24-hour ticker updates from Binance's public market-data WebSocket. It runs in the browser
/// (Blazor WebAssembly uses the browser's WebSocket API), so it needs no server. Browsers do not apply CORS to
/// WebSockets, and the GitHub Pages host serves nothing but static files.
/// </summary>
public sealed class BinanceRealtimeFeed : IRealtimePriceFeed
{
    public static readonly Uri DefaultBaseUri = new("wss://stream.binance.com:9443");

    private static readonly TimeSpan InitialBackoff = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);

    private readonly Uri _baseUri;

    public BinanceRealtimeFeed(Uri? baseUri = null)
    {
        _baseUri = baseUri ?? DefaultBaseUri;
    }

    public async IAsyncEnumerable<LiveTick> StreamAsync(
        IReadOnlyList<string> symbols,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (symbols.Count == 0)
        {
            yield break;
        }

        var uri = CombinedStreamUri(symbols);
        var backoff = InitialBackoff;

        while (!cancellationToken.IsCancellationRequested)
        {
            var socket = await ConnectAsync(uri, cancellationToken);
            if (socket is null)
            {
                await Task.Delay(backoff, cancellationToken);
                backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks));
                continue;
            }

            backoff = InitialBackoff;

            try
            {
                while (true)
                {
                    var message = await ReceiveAsync(socket, cancellationToken);
                    if (message is null)
                    {
                        break; // Closed or failed: reconnect.
                    }

                    if (BinanceTickerParser.Parse(message) is { } tick)
                    {
                        yield return tick;
                    }
                }
            }
            finally
            {
                socket.Dispose();
            }
        }
    }

    /// <summary>One connection to the combined stream, e.g. wss://…/stream?streams=btcusdt@ticker/ethusdt@ticker.</summary>
    internal Uri CombinedStreamUri(IEnumerable<string> symbols)
    {
        var streams = string.Join('/', symbols.Select(symbol => symbol.ToLowerInvariant() + "@ticker"));
        return new Uri(_baseUri, "/stream?streams=" + streams);
    }

    private static async Task<ClientWebSocket?> ConnectAsync(Uri uri, CancellationToken cancellationToken)
    {
        var socket = new ClientWebSocket();
        try
        {
            await socket.ConnectAsync(uri, cancellationToken);
            return socket;
        }
        catch (Exception exception) when (exception is WebSocketException or IOException or HttpRequestException)
        {
            socket.Dispose();
            return null;
        }
    }

    /// <summary>Reads one complete text message. Returns null when the socket closes or fails.</summary>
    private static async Task<string?> ReceiveAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[8 * 1024];
        using var message = new MemoryStream();

        try
        {
            while (true)
            {
                var result = await socket.ReceiveAsync(buffer, cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return null;
                }

                message.Write(buffer, 0, result.Count);
                if (result.EndOfMessage)
                {
                    return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                }
            }
        }
        catch (Exception exception) when (exception is WebSocketException or IOException)
        {
            return null;
        }
    }
}
