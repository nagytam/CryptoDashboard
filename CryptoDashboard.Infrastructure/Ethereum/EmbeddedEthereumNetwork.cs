using System.Reflection;
using CryptoDashboard.Application.Ethereum;
using CryptoDashboard.Domain.Ethereum;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Ethereum;

/// <summary>
/// The Ethereum network file embedded into this assembly: <c>network/Ethereum.txt.gz</c>, written by CryptoUpdater.
/// Rows are "Date;Transactions;GasSlowGwei;GasAverageGwei;GasFastGwei;BaseFeeGwei".
/// </summary>
public sealed class EmbeddedEthereumNetwork : IEthereumNetwork
{
    private const string ResourceName = "network/Ethereum.txt.gz";
    private const int Columns = 6;

    private readonly Lazy<IReadOnlyList<EthereumDay>> _history;

    public EmbeddedEthereumNetwork()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the Ethereum file.</param>
    public EmbeddedEthereumNetwork(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<EthereumDay>>(() => Load(resources));
    }

    public IReadOnlyList<EthereumDay> History => _history.Value;

    private static IReadOnlyList<EthereumDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null)
            .Select(row => new EthereumDay(
                row.Date!.Value,
                EmbeddedTable.Number(row.Cells[1]),
                EmbeddedTable.Number(row.Cells[2]),
                EmbeddedTable.Number(row.Cells[3]),
                EmbeddedTable.Number(row.Cells[4]),
                EmbeddedTable.Number(row.Cells[5])))
            .OrderBy(day => day.Date)
            .ToList();
}
