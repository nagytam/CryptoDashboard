using System.Reflection;
using CryptoDashboard.Application.Derivatives;
using CryptoDashboard.Domain.Derivatives;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Derivatives;

/// <summary>
/// The ratio file embedded into this assembly: <c>derivatives/LongShortRatios.txt.gz</c>, written by CryptoUpdater with one row per
/// market and day. Rows are "Date;Symbol;TopTraderLongShortRatio;TakerBuySellRatio".
/// </summary>
public sealed class EmbeddedDerivativeRatios : IDerivativeRatios
{
    private const string ResourceName = "derivatives/LongShortRatios.txt.gz";
    private const int Columns = 4;

    private readonly Lazy<IReadOnlyList<DerivativeRatioDay>> _history;

    public EmbeddedDerivativeRatios()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the ratio file.</param>
    public EmbeddedDerivativeRatios(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<DerivativeRatioDay>>(() => Load(resources));
    }

    public IReadOnlyList<DerivativeRatioDay> History => _history.Value;

    private static IReadOnlyList<DerivativeRatioDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0)
            .Select(row => new DerivativeRatioDay(
                row.Date!.Value,
                row.Cells[1],
                EmbeddedTable.Number(row.Cells[2]),
                EmbeddedTable.Number(row.Cells[3])))
            .OrderBy(day => day.Date)
            .ThenBy(day => day.Symbol, StringComparer.Ordinal)
            .ToList();
}
