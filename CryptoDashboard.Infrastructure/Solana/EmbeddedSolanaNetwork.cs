using System.Reflection;
using CryptoDashboard.Application.Solana;
using CryptoDashboard.Domain.Solana;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Solana;

/// <summary>
/// The Solana network file embedded into this assembly: <c>network/Solana.txt.gz</c>, written by CryptoUpdater. Rows are
/// "Date;Epoch;Slot;Transactions;TransactionsPerSecond;SupplySol;CirculatingSol;Validators".
/// </summary>
public sealed class EmbeddedSolanaNetwork : ISolanaNetwork
{
    private const string ResourceName = "network/Solana.txt.gz";
    private const int Columns = 8;

    private readonly Lazy<IReadOnlyList<SolanaDay>> _history;

    public EmbeddedSolanaNetwork()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the Solana file.</param>
    public EmbeddedSolanaNetwork(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<SolanaDay>>(() => Load(resources));
    }

    public IReadOnlyList<SolanaDay> History => _history.Value;

    private static IReadOnlyList<SolanaDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && EmbeddedTable.Number(row.Cells[3]) is not null)
            .Select(row => new SolanaDay(
                row.Date!.Value,
                (long)(EmbeddedTable.Number(row.Cells[1]) ?? 0m),
                (long)(EmbeddedTable.Number(row.Cells[2]) ?? 0m),
                (long)EmbeddedTable.Number(row.Cells[3])!.Value,
                EmbeddedTable.Number(row.Cells[4]) ?? 0m,
                EmbeddedTable.Number(row.Cells[5]) ?? 0m,
                EmbeddedTable.Number(row.Cells[6]) ?? 0m,
                (int)(EmbeddedTable.Number(row.Cells[7]) ?? 0m)))
            .OrderBy(day => day.Date)
            .ToList();
}
