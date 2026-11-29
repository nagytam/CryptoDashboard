using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>
/// Port: a live stream of ticks for the given trading pairs. The stream runs until the token is cancelled;
/// the adapter is responsible for reconnecting when the connection drops. Symbols are the application's
/// (e.g. "BTCUSDT"); each adapter translates them to its exchange's format and back.
/// </summary>
public interface IRealtimePriceFeed
{
    /// <summary>The <see cref="RealtimeSources"/> name of this feed. Settings select feeds by it.</summary>
    string SourceName { get; }

    IAsyncEnumerable<LiveTick> StreamAsync(IReadOnlyList<string> symbols, CancellationToken cancellationToken);

    /// <summary>Raised when the connection drops or cannot be made and the adapter starts reconnecting.</summary>
    event Action? Reconnecting;
}
