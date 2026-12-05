using System.Reflection;
using CryptoDashboard.Application.Supply;
using CryptoDashboard.Domain.Supply;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Supply;

/// <summary>
/// The supply file embedded into this assembly: <c>supply/CoinSupply.txt.gz</c>, written by CryptoUpdater with one row per
/// coin and day. Rows are "Date;Symbol;CirculatingSupply;TotalSupply;MaxSupply".
/// </summary>
public sealed class EmbeddedCoinSupply : ICoinSupply
{
    private const string ResourceName = "supply/CoinSupply.txt.gz";
    private const int Columns = 5;

    private readonly Lazy<IReadOnlyList<CoinSupplyDay>> _history;

    public EmbeddedCoinSupply()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the supply file.</param>
    public EmbeddedCoinSupply(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<CoinSupplyDay>>(() => Load(resources));
    }

    public IReadOnlyList<CoinSupplyDay> History => _history.Value;

    private static IReadOnlyList<CoinSupplyDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0)
            .Select(row => new CoinSupplyDay(
                row.Date!.Value,
                row.Cells[1],
                EmbeddedTable.Number(row.Cells[2]),
                EmbeddedTable.Number(row.Cells[3]),
                EmbeddedTable.Number(row.Cells[4])))
            .OrderBy(day => day.Date)
            .ThenBy(day => day.Symbol, StringComparer.Ordinal)
            .ToList();
}
