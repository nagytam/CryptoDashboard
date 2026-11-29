using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>
/// Port: a live stream of ticks for the given trading pairs. The stream runs until the token is cancelled;
/// the adapter is responsible for reconnecting when the connection drops.
/// </summary>
public interface IRealtimePriceFeed
{
    IAsyncEnumerable<LiveTick> StreamAsync(IReadOnlyList<string> symbols, CancellationToken cancellationToken);
}
