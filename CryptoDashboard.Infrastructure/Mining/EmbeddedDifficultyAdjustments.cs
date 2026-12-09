using System.Reflection;
using CryptoDashboard.Application.Mining;
using CryptoDashboard.Domain.Mining;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Mining;

/// <summary>
/// The difficulty adjustment file embedded into this assembly: <c>mining/DifficultyAdjustment.txt.gz</c>, written by
/// CryptoUpdater with one snapshot a day. Rows are "Date;ProgressPercent;EstimatedChangePercent;RemainingBlocks;EstimatedRetargetDate;PreviousChangePercent".
/// </summary>
public sealed class EmbeddedDifficultyAdjustments : IDifficultyAdjustments
{
    private const string ResourceName = "mining/DifficultyAdjustment.txt.gz";
    private const int Columns = 6;

    private readonly Lazy<IReadOnlyList<DifficultyAdjustmentDay>> _history;

    public EmbeddedDifficultyAdjustments()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the difficulty file.</param>
    public EmbeddedDifficultyAdjustments(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<DifficultyAdjustmentDay>>(() => Load(resources));
    }

    public IReadOnlyList<DifficultyAdjustmentDay> History => _history.Value;

    private static IReadOnlyList<DifficultyAdjustmentDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (
                Date: EmbeddedTable.Date(cells[0]),
                Retarget: EmbeddedTable.Date(cells[4]),
                Progress: EmbeddedTable.Number(cells[1]),
                Change: EmbeddedTable.Number(cells[2]),
                Remaining: EmbeddedTable.Number(cells[3]),
                Previous: EmbeddedTable.Number(cells[5])))
            .Where(row => row.Date is not null && row.Retarget is not null
                && row.Progress is not null && row.Change is not null && row.Remaining is not null && row.Previous is not null)
            .Select(row => new DifficultyAdjustmentDay(
                row.Date!.Value,
                row.Progress!.Value,
                row.Change!.Value,
                (int)row.Remaining!.Value,
                row.Retarget!.Value,
                row.Previous!.Value))
            .OrderBy(day => day.Date)
            .ToList();
}
