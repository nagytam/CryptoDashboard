using CryptoDashboard.Application.StockIndices;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.StockIndices;
using CryptoDashboard.Infrastructure.Prices;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.StockIndices;

/// <summary>
/// The stock index candles embedded into this assembly at build time. CryptoUpdater writes one file per index into the
/// "indices" folder, <c>{CODE}.txt.gz</c>, in the same format as the coin files. An index whose file is missing has no level.
/// </summary>
public sealed class EmbeddedStockIndices : IStockIndices
{
    private readonly Lazy<Loaded> _loaded;

    public EmbeddedStockIndices()
    {
        _loaded = new Lazy<Loaded>(() => Load());
    }

    public IReadOnlyList<StockIndexLevel> Latest => _loaded.Value.Latest;

    public IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> History => _loaded.Value.History;

    private sealed record Loaded(
        IReadOnlyList<StockIndexLevel> Latest,
        IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> History);

    private static Loaded Load()
    {
        var levels = new List<StockIndexLevel>();
        var history = new Dictionary<string, IReadOnlyList<StockIndexCandle>>(StringComparer.Ordinal);
        foreach (var index in StockIndexCatalog.All)
        {
            var candles = ReadCandles(index.Code);
            if (candles.Count == 0)
            {
                continue;
            }

            var last = candles[^1];
            var previous = candles.Count > 1 ? candles[^2].Close : (decimal?)null;
            levels.Add(new StockIndexLevel(index, last.Date, last.Close, previous));
            history[index.Code] = candles.Select(candle => new StockIndexCandle(candle.Date, candle.Close)).ToList();
        }

        return new Loaded(levels, history);
    }

    private static IReadOnlyList<CoinPrice> ReadCandles(string code)
    {
        using var reader = DataFeedStore.OpenText($"indices/{code}.txt.gz");
        if (reader is null)
        {
            return [];
        }
        return PriceHistoryCsv.ReadCandles(reader);
    }
}
