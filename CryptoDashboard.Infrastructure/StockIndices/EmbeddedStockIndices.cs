using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.StockIndices;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.StockIndices;
using CryptoDashboard.Infrastructure.Prices;

namespace CryptoDashboard.Infrastructure.StockIndices;

/// <summary>
/// The stock index candles embedded into this assembly at build time. CryptoUpdater writes one file per index into the
/// "indices" folder, <c>{CODE}.txt.gz</c>, in the same format as the coin files. An index whose file is missing has no level.
/// </summary>
public sealed class EmbeddedStockIndices : IStockIndices
{
    private readonly Lazy<Loaded> _loaded;

    public EmbeddedStockIndices()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the index files.</param>
    public EmbeddedStockIndices(Assembly resources)
    {
        _loaded = new Lazy<Loaded>(() => Load(resources));
    }

    public IReadOnlyList<StockIndexLevel> Latest => _loaded.Value.Latest;

    public IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> History => _loaded.Value.History;

    private sealed record Loaded(
        IReadOnlyList<StockIndexLevel> Latest,
        IReadOnlyDictionary<string, IReadOnlyList<StockIndexCandle>> History);

    private static Loaded Load(Assembly assembly)
    {
        var levels = new List<StockIndexLevel>();
        var history = new Dictionary<string, IReadOnlyList<StockIndexCandle>>(StringComparer.Ordinal);
        foreach (var index in StockIndexCatalog.All)
        {
            var candles = ReadCandles(assembly, index.Code);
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

    private static IReadOnlyList<CoinPrice> ReadCandles(Assembly assembly, string code)
    {
        using var stream = assembly.GetManifestResourceStream($"indices/{code}.txt.gz");
        if (stream is null)
        {
            return [];
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        return PriceHistoryCsv.ReadCandles(reader);
    }
}
