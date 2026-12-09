using System.Reflection;
using CryptoDashboard.Application.Mining;
using CryptoDashboard.Domain.Mining;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Mining;

/// <summary>
/// The mining pool file embedded into this assembly: <c>mining/MiningPools.txt.gz</c>, written by CryptoUpdater, one row
/// per pool and day. Rows are "Date;Pool;Blocks".
/// </summary>
public sealed class EmbeddedMiningPools : IMiningPools
{
    private const string ResourceName = "mining/MiningPools.txt.gz";
    private const int Columns = 3;

    private readonly Lazy<IReadOnlyList<MiningPoolDay>> _history;

    public EmbeddedMiningPools()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the mining file.</param>
    public EmbeddedMiningPools(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<MiningPoolDay>>(() => Load(resources));
    }

    public IReadOnlyList<MiningPoolDay> History => _history.Value;

    private static IReadOnlyList<MiningPoolDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0 && EmbeddedTable.Number(row.Cells[2]) is not null)
            .Select(row => new MiningPoolDay(row.Date!.Value, row.Cells[1], (int)EmbeddedTable.Number(row.Cells[2])!.Value))
            .OrderBy(day => day.Date)
            .ThenBy(day => day.Pool, StringComparer.Ordinal)
            .ToList();
}
