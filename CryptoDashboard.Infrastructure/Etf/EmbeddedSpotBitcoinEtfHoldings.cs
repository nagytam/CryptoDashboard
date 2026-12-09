using System.Reflection;
using CryptoDashboard.Application.Etf;
using CryptoDashboard.Domain.Etf;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Etf;

/// <summary>
/// The ETF holdings file embedded into this assembly: <c>etf/SpotBitcoinEtfHoldings.txt.gz</c>, written by CryptoUpdater
/// with one row per fund and the day of its holdings report. Rows are "Date;Ticker;SharesOutstanding;BitcoinHeld".
/// </summary>
public sealed class EmbeddedSpotBitcoinEtfHoldings : ISpotBitcoinEtfHoldings
{
    private const string ResourceName = "etf/SpotBitcoinEtfHoldings.txt.gz";
    private const int Columns = 4;

    private readonly Lazy<IReadOnlyList<SpotBitcoinEtfHolding>> _history;

    public EmbeddedSpotBitcoinEtfHoldings()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the holdings file.</param>
    public EmbeddedSpotBitcoinEtfHoldings(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<SpotBitcoinEtfHolding>>(() => Load(resources));
    }

    public IReadOnlyList<SpotBitcoinEtfHolding> History => _history.Value;

    private static IReadOnlyList<SpotBitcoinEtfHolding> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0
                && EmbeddedTable.Number(row.Cells[2]) is not null && EmbeddedTable.Number(row.Cells[3]) is not null)
            .Select(row => new SpotBitcoinEtfHolding(
                row.Date!.Value,
                row.Cells[1],
                EmbeddedTable.Number(row.Cells[2])!.Value,
                EmbeddedTable.Number(row.Cells[3])!.Value))
            .OrderBy(holding => holding.Date)
            .ThenBy(holding => holding.Ticker, StringComparer.Ordinal)
            .ToList();
}
