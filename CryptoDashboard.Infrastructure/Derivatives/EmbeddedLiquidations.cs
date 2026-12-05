using System.Globalization;
using System.Reflection;
using CryptoDashboard.Application.Derivatives;
using CryptoDashboard.Domain.Derivatives;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Derivatives;

/// <summary>
/// The liquidation file embedded into this assembly: <c>derivatives/Liquidations.txt.gz</c>, written by CryptoUpdater with one row per
/// coin, hour and price band. Rows are "Hour;Symbol;Price;LongUsd;ShortUsd", where Hour is "yyyy-MM-dd HH" in UTC.
/// </summary>
public sealed class EmbeddedLiquidations : ILiquidations
{
    private const string ResourceName = "derivatives/Liquidations.txt.gz";
    private const int Columns = 5;
    private const string HourFormat = "yyyy-MM-dd HH";

    private readonly Lazy<IReadOnlyList<LiquidationBucket>> _history;

    public EmbeddedLiquidations()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the liquidation file.</param>
    public EmbeddedLiquidations(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<LiquidationBucket>>(() => Load(resources));
    }

    public IReadOnlyList<LiquidationBucket> History => _history.Value;

    private static IReadOnlyList<LiquidationBucket> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Hour: Hour(cells[0]), Cells: cells))
            .Where(row => row.Hour is not null && row.Cells[1].Length > 0)
            .Select(row => new LiquidationBucket(
                row.Hour!.Value,
                row.Cells[1],
                EmbeddedTable.Number(row.Cells[2]) ?? 0m,
                EmbeddedTable.Number(row.Cells[3]) ?? 0m,
                EmbeddedTable.Number(row.Cells[4]) ?? 0m))
            .OrderBy(bucket => bucket.Hour)
            .ThenBy(bucket => bucket.Symbol, StringComparer.Ordinal)
            .ThenBy(bucket => bucket.Price)
            .ToList();

    private static DateTime? Hour(string cell) =>
        DateTime.TryParseExact(cell, HourFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var hour) ? hour : null;
}
