using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Stocks;
using CryptoDashboard.Infrastructure.Prices;

namespace CryptoDashboard.Infrastructure.Stocks;

/// <summary>
/// The stock market files embedded into this assembly at build time. CryptoUpdater writes them into the "stocks" folder:
/// <c>StockFundamentals.txt.gz</c> lists the companies in rank order, and each company has its daily candles in
/// <c>{SYMBOL}.txt.gz</c>. A company whose candle file is missing has no candles.
/// </summary>
public sealed class EmbeddedStockMarket : IStockMarket
{
    /// <summary>The embedded resource name of the fundamentals file, as set in the project file.</summary>
    public const string FundamentalsResource = "stocks/StockFundamentals.txt.gz";

    private readonly Lazy<IReadOnlyList<Stock>> _stocks;

    public EmbeddedStockMarket()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the stock files.</param>
    public EmbeddedStockMarket(Assembly resources)
    {
        _stocks = new Lazy<IReadOnlyList<Stock>>(() => Load(resources));
    }

    public IReadOnlyList<Stock> Stocks => _stocks.Value;

    private static IReadOnlyList<Stock> Load(Assembly assembly)
    {
        List<StockFundamentals> rows;
        using (var stream = assembly.GetManifestResourceStream(FundamentalsResource))
        {
            if (stream is null)
            {
                return [];
            }

            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
            rows = StockFundamentalsCsv.ReadRows(reader);
        }

        var stocks = new List<Stock>();
        foreach (var row in rows.OrderBy(row => row.Rank))
        {
            stocks.Add(new Stock(row, ReadCandles(assembly, row.Symbol)));
        }

        return stocks;
    }

    private static IReadOnlyList<CoinPrice> ReadCandles(Assembly assembly, string symbol)
    {
        using var stream = assembly.GetManifestResourceStream($"stocks/{symbol}.txt.gz");
        if (stream is null)
        {
            return [];
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        return PriceHistoryCsv.ReadCandles(reader);
    }
}
