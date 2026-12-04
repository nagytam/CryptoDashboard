using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using CryptoDashboard.Application.BitcoinNetwork;
using CryptoDashboard.Domain.Network;
using CryptoDashboard.Infrastructure.WebSockets;

namespace CryptoDashboard.Infrastructure.BitcoinNetwork.Mempool;

/// <summary>
/// Adapter: streams the blocks of mempool.space's public WebSocket. It subscribes to the "blocks" channel after
/// connecting and reconnects with a growing backoff when the socket closes or fails, as the price feeds do.
/// Browsers do not apply CORS to WebSockets, so the feed needs no server.
/// </summary>
public sealed class MempoolBlockFeed : IBitcoinBlockFeed
{
    public static readonly Uri DefaultUri = new("wss://mempool.space/api/v1/ws");

    private static readonly TimeSpan InitialBackoff = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);

    private readonly Uri _uri;

    public MempoolBlockFeed(Uri? uri = null)
    {
        _uri = uri ?? DefaultUri;
    }

    public string SourceName => BlockStreamSources.MempoolSpace.Name;

    /// <inheritdoc />
    public event Action? Connected;

    /// <inheritdoc />
    public event Action? Reconnecting;

    public async IAsyncEnumerable<BitcoinBlock> StreamAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var backoff = InitialBackoff;

        while (!cancellationToken.IsCancellationRequested)
        {
            var socket = await WebSocketText.ConnectAsync(_uri, cancellationToken);
            if (socket is null || !await TrySubscribeAsync(socket, cancellationToken))
            {
                socket?.Dispose();
                NotifyReconnecting(cancellationToken);
                await Task.Delay(backoff, cancellationToken);
                backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks));
                continue;
            }

            backoff = InitialBackoff;
            Connected?.Invoke();

            try
            {
                while (true)
                {
                    var message = await WebSocketText.ReceiveAsync(socket, cancellationToken);
                    if (message is null)
                    {
                        break; // Closed or failed: reconnect.
                    }

                    foreach (var block in MempoolBlockParser.Parse(message))
                    {
                        yield return block;
                    }
                }
            }
            finally
            {
                socket.Dispose();
            }

            NotifyReconnecting(cancellationToken);
        }
    }

    private static async Task<bool> TrySubscribeAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        try
        {
            await WebSocketText.SendAsync(socket, "{\"action\":\"want\",\"data\":[\"blocks\"]}", cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is WebSocketException or IOException)
        {
            return false;
        }
    }

    /// <summary>Tells the page that the stream is reconnecting. Not raised when the stream is being stopped on purpose.</summary>
    private void NotifyReconnecting(CancellationToken cancellationToken)
    {
        if (!cancellationToken.IsCancellationRequested)
        {
            Reconnecting?.Invoke();
        }
    }
}
