using CryptoDashboard.Domain.Mempool;

namespace CryptoDashboard.Application.Mempool;

/// <summary>Port: the daily snapshots of the Bitcoin mempool and the Lightning Network, oldest first. The infrastructure layer decides where they come from.</summary>
public interface IBitcoinMempool
{
    IReadOnlyList<BitcoinMempoolDay> History { get; }
}
