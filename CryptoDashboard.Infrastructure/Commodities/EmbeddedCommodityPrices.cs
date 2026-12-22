using CryptoDashboard.Application.Commodities;
using CryptoDashboard.Domain.Commodities;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.StockIndices;
using CryptoDashboard.Infrastructure.Prices;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Commodities;

/// <summary>
/// The commodity futures files embedded into this assembly at build time. CryptoUpdater writes one file per commodity into the
/// "commodities" folder, <c>{CODE}.txt.gz</c>, in the same format as the coin files. A commodity whose file is missing has no entry.
/// </summary>
public sealed class EmbeddedCommodityPrices : ICommodityPrices
{
    private readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>>> _history;

    public EmbeddedCommodityPrices()
    {
        _history = new Lazy<IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>>>(() => Load());
    }

    public IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> History => _history.Value;

    private static IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> Load()
    {
        var history = new Dictionary<string, IReadOnlyList<StockIndexCandle>>(StringComparer.Ordinal);
        foreach (var code in CommodityCatalog.All.Select(commodity => commodity.Code))
        {
            using var reader = DataFeedStore.OpenText($"commodities/{code}.txt.gz");
            if (reader is null)
            {
                continue;
            }
            var candles = PriceHistoryCsv.ReadCandles(reader);
            if (candles.Count > 0)
            {
                history[code] = candles.Select(candle => new StockIndexCandle(candle.Date, candle.Close)).ToList();
            }
        }

        return history;
    }
}
