using System.Reflection;
using CryptoDashboard.Application.Etf;
using CryptoDashboard.Domain.Etf;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Etf;

/// <summary>
/// The spot Bitcoin ETF file embedded into this assembly: <c>etf/SpotBitcoinEtfs.txt.gz</c>, written by CryptoUpdater, one row
/// per fund and day. Rows are "Date;Ticker;Close;Volume".
/// </summary>
public sealed class EmbeddedSpotBitcoinEtfs : ISpotBitcoinEtfs
{
    private const string ResourceName = "etf/SpotBitcoinEtfs.txt.gz";
    private const int Columns = 4;

    private readonly Lazy<IReadOnlyList<SpotBitcoinEtfDay>> _history;

    public EmbeddedSpotBitcoinEtfs()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the ETF file.</param>
    public EmbeddedSpotBitcoinEtfs(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<SpotBitcoinEtfDay>>(() => Load(resources));
    }

    public IReadOnlyList<SpotBitcoinEtfDay> History => _history.Value;

    private static IReadOnlyList<SpotBitcoinEtfDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0
                && EmbeddedTable.Number(row.Cells[2]) is not null && EmbeddedTable.Number(row.Cells[3]) is not null)
            .Select(row => new SpotBitcoinEtfDay(
                row.Date!.Value,
                row.Cells[1],
                EmbeddedTable.Number(row.Cells[2])!.Value,
                EmbeddedTable.Number(row.Cells[3])!.Value))
            .OrderBy(day => day.Date)
            .ThenBy(day => day.Ticker, StringComparer.Ordinal)
            .ToList();
}
