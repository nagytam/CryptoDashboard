using System.Reflection;
using CryptoDashboard.Application.Treasuries;
using CryptoDashboard.Domain.Treasuries;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Treasuries;

/// <summary>
/// The bitcoin treasury company file embedded into this assembly: <c>treasuries/BitcoinTreasuryCompanies.txt.gz</c>, written by
/// CryptoUpdater, one row per company and day. Rows have 16 cells, see <see cref="Columns"/>.
/// </summary>
public sealed class EmbeddedBitcoinTreasuryCompanies : IBitcoinTreasuryCompanies
{
    private const string ResourceName = "treasuries/BitcoinTreasuryCompanies.txt.gz";
    private const int Columns = 16;

    private readonly Lazy<IReadOnlyList<BitcoinTreasuryCompanyDay>> _history;

    public EmbeddedBitcoinTreasuryCompanies()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the treasury file.</param>
    public EmbeddedBitcoinTreasuryCompanies(Assembly resources)
    {
        _history = new Lazy<IReadOnlyList<BitcoinTreasuryCompanyDay>>(() => Load(resources));
    }

    public IReadOnlyList<BitcoinTreasuryCompanyDay> History => _history.Value;

    private static IReadOnlyList<BitcoinTreasuryCompanyDay> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0 && EmbeddedTable.Number(row.Cells[4]) is not null)
            .Select(row => Row(row.Date!.Value, row.Cells))
            .OrderBy(row => row.Date)
            .ThenBy(row => row.Symbol, StringComparer.Ordinal)
            .ToList();

    // The cells are: Date;Symbol;Name;Country;Holdings;EntryValueUsd;CurrentValueUsd;SupplyShare;Exchange;Currency;PriceUsd;
    // MarketCapUsd;SharesOutstanding;High52WeekUsd;Low52WeekUsd;ChangePercent. Text cells keep their empty value.
    private static BitcoinTreasuryCompanyDay Row(DateOnly date, string[] cells) => new(
        date,
        cells[1],
        cells[2],
        cells[3],
        EmbeddedTable.Number(cells[4])!.Value,
        EmbeddedTable.Number(cells[5]),
        EmbeddedTable.Number(cells[6]),
        EmbeddedTable.Number(cells[7]),
        cells[8],
        cells[9],
        EmbeddedTable.Number(cells[10]),
        EmbeddedTable.Number(cells[11]),
        EmbeddedTable.Number(cells[12]),
        EmbeddedTable.Number(cells[13]),
        EmbeddedTable.Number(cells[14]),
        EmbeddedTable.Number(cells[15]));
}
