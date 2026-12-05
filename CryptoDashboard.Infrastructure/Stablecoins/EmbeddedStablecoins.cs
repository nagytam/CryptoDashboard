using System.Reflection;
using CryptoDashboard.Application.Stablecoins;
using CryptoDashboard.Domain.Stablecoins;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Stablecoins;

/// <summary>
/// The stablecoin files embedded into this assembly, written by CryptoUpdater: <c>stablecoins/TotalStablecoins.txt.gz</c>
/// ("Date;TotalUsd", one row a day) and <c>stablecoins/TopStablecoins.txt.gz</c> ("Date;Symbol;Name;CirculatingUsd;Price",
/// the largest stablecoins at each run).
/// </summary>
public sealed class EmbeddedStablecoins : IStablecoins
{
    private const string TotalResource = "stablecoins/TotalStablecoins.txt.gz";
    private const string TopResource = "stablecoins/TopStablecoins.txt.gz";

    private readonly Lazy<IReadOnlyList<StablecoinDay>> _totals;
    private readonly Lazy<IReadOnlyList<StablecoinSnapshot>> _largest;

    public EmbeddedStablecoins()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the stablecoin files.</param>
    public EmbeddedStablecoins(Assembly resources)
    {
        _totals = new Lazy<IReadOnlyList<StablecoinDay>>(() => LoadTotals(resources));
        _largest = new Lazy<IReadOnlyList<StablecoinSnapshot>>(() => LoadLargest(resources));
    }

    public IReadOnlyList<StablecoinDay> TotalHistory => _totals.Value;

    public IReadOnlyList<StablecoinSnapshot> Largest => _largest.Value;

    private static IReadOnlyList<StablecoinDay> LoadTotals(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, TotalResource, 2)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Total: EmbeddedTable.Number(cells[1])))
            .Where(row => row.Date is not null && row.Total is not null)
            .Select(row => new StablecoinDay(row.Date!.Value, row.Total!.Value))
            .OrderBy(day => day.Date)
            .ToList();

    private static IReadOnlyList<StablecoinSnapshot> LoadLargest(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, TopResource, 5)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0)
            .Select(row => new StablecoinSnapshot(
                row.Date!.Value,
                row.Cells[1],
                row.Cells[2],
                EmbeddedTable.Number(row.Cells[3]),
                EmbeddedTable.Number(row.Cells[4])))
            .OrderBy(snapshot => snapshot.Date)
            .ToList();
}
