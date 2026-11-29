using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Infrastructure.Prices.WebSockets;

/// <summary>
/// The connection handling shared by the exchange feeds: connect from the browser, subscribe, read text messages,
/// and reconnect with a growing backoff when the socket closes or fails. Browsers do not apply CORS to WebSockets,
/// so the feeds need no server. Each exchange supplies its URI, its subscription messages and its message parser.
/// </summary>
public abstract class WebSocketRealtimeFeed : IRealtimePriceFeed
{
    private static readonly TimeSpan InitialBackoff = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);

    public abstract string SourceName { get; }

    /// <inheritdoc />
    public event Action? Reconnecting;

    /// <summary>The URI to connect to for the given application symbols.</summary>
    protected abstract Uri CreateUri(IReadOnlyList<string> symbols);

    /// <summary>Sends the subscription messages after connecting. Called again on every reconnect.</summary>
    protected virtual Task SubscribeAsync(ClientWebSocket socket, IReadOnlyList<string> symbols, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    /// <summary>Turns one text message into a tick, or null for anything else (acknowledgements, heartbeats, errors).</summary>
    protected abstract LiveTick? Parse(string message);

    public async IAsyncEnumerable<LiveTick> StreamAsync(
        IReadOnlyList<string> symbols,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (symbols.Count == 0)
        {
            yield break;
        }

        var uri = CreateUri(symbols);
        var backoff = InitialBackoff;

        while (!cancellationToken.IsCancellationRequested)
        {
            var socket = await ConnectAsync(uri, cancellationToken);
            if (socket is null || !await TrySubscribeAsync(socket, symbols, cancellationToken))
            {
                socket?.Dispose();
                NotifyReconnecting(cancellationToken);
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

                    if (Parse(message) is { } tick)
                    {
                        yield return tick;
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

    /// <summary>Tells the service that the stream is reconnecting. Not raised when the stream is being stopped on purpose.</summary>
    private void NotifyReconnecting(CancellationToken cancellationToken)
    {
        if (!cancellationToken.IsCancellationRequested)
        {
            Reconnecting?.Invoke();
        }
    }

    /// <summary>Sends `text` as one WebSocket text frame.</summary>
    protected static Task SendTextAsync(ClientWebSocket socket, string text, CancellationToken cancellationToken) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, endOfMessage: true, cancellationToken);

    private async Task<bool> TrySubscribeAsync(ClientWebSocket socket, IReadOnlyList<string> symbols, CancellationToken cancellationToken)
    {
        try
        {
            await SubscribeAsync(socket, symbols, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is WebSocketException or IOException)
        {
            return false;
        }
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
