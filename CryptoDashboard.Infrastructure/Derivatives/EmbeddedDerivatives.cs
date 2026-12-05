using System.Reflection;
using CryptoDashboard.Application.Derivatives;
using CryptoDashboard.Domain.Derivatives;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Derivatives;

/// <summary>
/// The derivatives file embedded into this assembly: <c>derivatives/Derivatives.txt.gz</c>, written by CryptoUpdater with one row
/// per market and day. Rows are "Date;Symbol;FundingRate;OpenInterestUsd;LongShortRatio".
/// </summary>
public sealed class EmbeddedDerivatives : IDerivatives
{
    private const string ResourceName = "derivatives/Derivatives.txt.gz";
    private const int Columns = 5;

    private readonly Lazy<IReadOnlyList<DerivativesDay>> _history;

    public EmbeddedDerivatives()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the derivatives file.</param>
    public EmbeddedDerivatives(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<DerivativesDay>>(() => Load(resources));
    }

    public IReadOnlyList<DerivativesDay> History => _history.Value;

    private static IReadOnlyList<DerivativesDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0)
            .Select(row => new DerivativesDay(
                row.Date!.Value,
                row.Cells[1],
                EmbeddedTable.Number(row.Cells[2]),
                EmbeddedTable.Number(row.Cells[3]),
                EmbeddedTable.Number(row.Cells[4])))
            .OrderBy(day => day.Date)
            .ThenBy(day => day.Symbol, StringComparer.Ordinal)
            .ToList();
}
