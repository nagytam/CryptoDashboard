using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Commodities;
using CryptoDashboard.Domain.Commodities;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.StockIndices;
using CryptoDashboard.Infrastructure.Prices;

namespace CryptoDashboard.Infrastructure.Commodities;

/// <summary>
/// The commodity futures files embedded into this assembly at build time. CryptoUpdater writes one file per commodity into the
/// "commodities" folder, <c>{CODE}.txt.gz</c>, in the same format as the coin files. A commodity whose file is missing has no entry.
/// </summary>
public sealed class EmbeddedCommodityPrices : ICommodityPrices
{
    private readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>>> _history;

    public EmbeddedCommodityPrices()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the commodity files.</param>
    public EmbeddedCommodityPrices(Assembly resources)
    {
        _history = new Lazy<IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>>>(() => Load(resources));
    }

    public IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> History => _history.Value;

    private static IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> Load(Assembly assembly)
    {
        var history = new Dictionary<string, IReadOnlyList<StockIndexCandle>>(StringComparer.Ordinal);
        foreach (var code in CommodityCatalog.All.Select(commodity => commodity.Code))
        {
            using var stream = assembly.GetManifestResourceStream($"commodities/{code}.txt.gz");
            if (stream is null)
            {
                continue;
            }

            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
            var candles = PriceHistoryCsv.ReadCandles(reader);
            if (candles.Count > 0)
            {
                history[code] = candles.Select(candle => new StockIndexCandle(candle.Date, candle.Close)).ToList();
            }
        }

        return history;
    }
}
