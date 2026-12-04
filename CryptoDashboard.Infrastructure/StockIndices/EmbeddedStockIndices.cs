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
    private readonly Lazy<IReadOnlyList<StockIndexLevel>> _latest;

    public EmbeddedStockIndices()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the index files.</param>
    public EmbeddedStockIndices(Assembly resources)
    {
        _latest = new Lazy<IReadOnlyList<StockIndexLevel>>(() => Load(resources));
    }

    public IReadOnlyList<StockIndexLevel> Latest => _latest.Value;

    private static IReadOnlyList<StockIndexLevel> Load(Assembly assembly)
    {
        var levels = new List<StockIndexLevel>();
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
        }

        return levels;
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
