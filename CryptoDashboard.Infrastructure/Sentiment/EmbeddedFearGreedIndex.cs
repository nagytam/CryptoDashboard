using CryptoDashboard.Application.Sentiment;
using CryptoDashboard.Domain.Sentiment;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Sentiment;

/// <summary>
/// The Fear and Greed file embedded into this assembly: <c>sentiment/FearGreed.txt.gz</c>, written by CryptoUpdater.
/// Rows are "Date;Value".
/// </summary>
public sealed class EmbeddedFearGreedIndex : IFearGreedIndex
{
    private const string ResourceName = "sentiment/FearGreed.txt.gz";
    private const int Columns = 2;

    private readonly Lazy<IReadOnlyList<FearGreedDay>> _history;

    public EmbeddedFearGreedIndex()
    {
        _history = new Lazy<IReadOnlyList<FearGreedDay>>(() => Load());
    }

    public IReadOnlyList<FearGreedDay> History => _history.Value;

    private static IReadOnlyList<FearGreedDay> Load() =>
        EmbeddedTable.Rows(ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Value: EmbeddedTable.Number(cells[1])))
            .Where(row => row.Date is not null && row.Value is >= 0m and <= 100m)
            .Select(row => new FearGreedDay(row.Date!.Value, (int)row.Value!.Value))
            .OrderBy(day => day.Date)
            .ToList();
}
