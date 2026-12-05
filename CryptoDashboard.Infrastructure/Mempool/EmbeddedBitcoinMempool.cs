using System.Reflection;
using CryptoDashboard.Application.Mempool;
using CryptoDashboard.Domain.Mempool;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Mempool;

/// <summary>
/// The mempool file embedded into this assembly: <c>network/BitcoinMempool.txt.gz</c>, written by CryptoUpdater with one
/// snapshot a day. Rows are "Date;FastestFeeSatVb;HalfHourFeeSatVb;HourFeeSatVb;EconomyFeeSatVb;MempoolTransactions;MempoolVsizeMvb;LightningNodes;LightningChannels;LightningCapacityBtc".
/// </summary>
public sealed class EmbeddedBitcoinMempool : IBitcoinMempool
{
    private const string ResourceName = "network/BitcoinMempool.txt.gz";
    private const int Columns = 10;

    private readonly Lazy<IReadOnlyList<BitcoinMempoolDay>> _history;

    public EmbeddedBitcoinMempool()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the mempool file.</param>
    public EmbeddedBitcoinMempool(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<BitcoinMempoolDay>>(() => Load(resources));
    }

    public IReadOnlyList<BitcoinMempoolDay> History => _history.Value;

    private static IReadOnlyList<BitcoinMempoolDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null)
            .Select(row => new BitcoinMempoolDay(
                row.Date!.Value,
                EmbeddedTable.Number(row.Cells[1]),
                EmbeddedTable.Number(row.Cells[2]),
                EmbeddedTable.Number(row.Cells[3]),
                EmbeddedTable.Number(row.Cells[4]),
                EmbeddedTable.Number(row.Cells[5]),
                EmbeddedTable.Number(row.Cells[6]),
                EmbeddedTable.Number(row.Cells[7]),
                EmbeddedTable.Number(row.Cells[8]),
                EmbeddedTable.Number(row.Cells[9])))
            .OrderBy(day => day.Date)
            .ToList();
}
