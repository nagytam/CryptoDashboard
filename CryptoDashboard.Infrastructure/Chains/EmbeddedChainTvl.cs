using System.Reflection;
using CryptoDashboard.Application.Chains;
using CryptoDashboard.Domain.Chains;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Chains;

/// <summary>
/// The value locked per blockchain file embedded into this assembly: <c>chains/ChainTvl.txt.gz</c>, written by CryptoUpdater
/// from DefiLlama, one row per chain and day. Rows are "Date;Chain;Tvl".
/// </summary>
public sealed class EmbeddedChainTvl : IChainTvl
{
    private const string ResourceName = "chains/ChainTvl.txt.gz";
    private const int Columns = 3;

    private readonly Lazy<IReadOnlyList<ChainTvlDay>> _history;

    public EmbeddedChainTvl()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the chain file.</param>
    public EmbeddedChainTvl(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<ChainTvlDay>>(() => Load(resources));
    }

    public IReadOnlyList<ChainTvlDay> History => _history.Value;

    private static IReadOnlyList<ChainTvlDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0 && EmbeddedTable.Number(row.Cells[2]) is not null)
            .Select(row => new ChainTvlDay(row.Date!.Value, row.Cells[1], EmbeddedTable.Number(row.Cells[2])!.Value))
            .OrderBy(day => day.Date)
            .ThenBy(day => day.Chain, StringComparer.Ordinal)
            .ToList();
}
