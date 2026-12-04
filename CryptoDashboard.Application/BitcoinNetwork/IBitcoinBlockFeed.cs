using CryptoDashboard.Domain.Network;

namespace CryptoDashboard.Application.BitcoinNetwork;

/// <summary>
/// Port: a live stream of the Bitcoin blocks as they are found, oldest first. The stream runs until the token is
/// cancelled; the adapter reconnects when the connection drops. The name is the <c>DataSource</c> name of the block
/// explorer, such as "mempool.space".
/// </summary>
public interface IBitcoinBlockFeed
{
    /// <summary>The <see cref="BlockStreamSources"/> name of this feed.</summary>
    string SourceName { get; }

    IAsyncEnumerable<BitcoinBlock> StreamAsync(CancellationToken cancellationToken);

    /// <summary>Raised each time the connection is open and subscribed, including after a reconnect.</summary>
    event Action? Connected;

    /// <summary>Raised when the connection drops or cannot be made and the adapter starts reconnecting.</summary>
    event Action? Reconnecting;
}
