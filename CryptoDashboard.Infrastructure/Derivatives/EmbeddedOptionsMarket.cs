using System.Reflection;
using CryptoDashboard.Application.Derivatives;
using CryptoDashboard.Domain.Derivatives;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Derivatives;

/// <summary>
/// The options file embedded into this assembly: <c>options/Options.txt.gz</c>, written by CryptoUpdater with one row per
/// currency and day. Rows are "Date;Currency;SpotUsd;CallOpenInterestUsd;PutOpenInterestUsd;CallVolumeUsd;PutVolumeUsd;ImpliedVolatility30d".
/// </summary>
public sealed class EmbeddedOptionsMarket : IOptionsMarket
{
    private const string ResourceName = "options/Options.txt.gz";
    private const int Columns = 8;

    private readonly Lazy<IReadOnlyList<OptionsDay>> _history;

    public EmbeddedOptionsMarket()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the options file.</param>
    public EmbeddedOptionsMarket(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<OptionsDay>>(() => Load(resources));
    }

    public IReadOnlyList<OptionsDay> History => _history.Value;

    private static IReadOnlyList<OptionsDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0)
            .Select(row => new OptionsDay(
                row.Date!.Value,
                row.Cells[1],
                EmbeddedTable.Number(row.Cells[2]) ?? 0m,
                EmbeddedTable.Number(row.Cells[3]) ?? 0m,
                EmbeddedTable.Number(row.Cells[4]) ?? 0m,
                EmbeddedTable.Number(row.Cells[5]) ?? 0m,
                EmbeddedTable.Number(row.Cells[6]) ?? 0m,
                EmbeddedTable.Number(row.Cells[7])))
            .OrderBy(day => day.Date)
            .ThenBy(day => day.Currency, StringComparer.Ordinal)
            .ToList();
}
