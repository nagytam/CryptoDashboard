using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Network;

/// <summary>
/// One block of the Bitcoin blockchain, as a block explorer reports it when the block is found.
/// </summary>
/// <param name="Height">The height of the block: the number of blocks before it, counting from the genesis block.</param>
/// <param name="Hash">The block hash, in the usual hexadecimal form.</param>
/// <param name="Time">When the miner stamped the block, in UTC.</param>
/// <param name="TransactionCount">The number of transactions in the block, including the coinbase transaction.</param>
/// <param name="SizeBytes">The size of the block in bytes.</param>
/// <param name="Weight">The weight of the block in weight units, which is what the block size limit applies to.</param>
/// <param name="PoolName">The mining pool that found the block, or null when the explorer does not name one.</param>
/// <param name="TotalFeesSats">The transaction fees the block collects, in satoshis, or null when the explorer does not report them.</param>
public sealed record BitcoinBlock(
    long Height,
    string Hash,
    DateTimeOffset Time,
    int TransactionCount,
    long SizeBytes,
    long Weight,
    string? PoolName,
    long? TotalFeesSats);

/// <summary>The block explorers that stream new Bitcoin blocks live.</summary>
public static class BlockStreamSources
{
    /// <summary>mempool.space: its public WebSocket announces each new block as it is found.</summary>
    public static readonly DataSource MempoolSpace = new("mempool.space", "https://mempool.space/", DataSourceKind.LiveBlocks);

    public static readonly IReadOnlyList<DataSource> All = [MempoolSpace];
}
