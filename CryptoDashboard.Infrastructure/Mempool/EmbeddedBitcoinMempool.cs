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
    {
        _history = new Lazy<IReadOnlyList<BitcoinMempoolDay>>(() => Load());
    }

    public IReadOnlyList<BitcoinMempoolDay> History => _history.Value;

    private static IReadOnlyList<BitcoinMempoolDay> Load() =>
        EmbeddedTable.Rows(ResourceName, Columns)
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
