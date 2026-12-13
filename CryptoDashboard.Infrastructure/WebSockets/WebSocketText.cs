using System.Net.WebSockets;
using System.Text;

namespace CryptoDashboard.Infrastructure.WebSockets;

/// <summary>
/// The text-frame plumbing shared by the realtime adapters: open a socket, send a text frame, and read one complete
/// text message. A failed connection or a closed socket is reported as null rather than as an exception, so the
/// caller can reconnect.
/// </summary>
public static class WebSocketText
{
    /// <summary>Sends `text` as one WebSocket text frame.</summary>
    public static Task SendAsync(ClientWebSocket socket, string text, CancellationToken cancellationToken) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, endOfMessage: true, cancellationToken);

    /// <summary>Opens a socket to the URI. Returns null when it cannot be opened; the caller disposes nothing in that case.</summary>
    public static async Task<ClientWebSocket?> ConnectAsync(Uri uri, CancellationToken cancellationToken)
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
    public static async Task<string?> ReceiveAsync(ClientWebSocket socket, CancellationToken cancellationToken)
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

#pragma warning disable S6966 // A MemoryStream writes synchronously, so there is nothing to await.
                message.Write(buffer, 0, result.Count);
#pragma warning restore S6966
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
