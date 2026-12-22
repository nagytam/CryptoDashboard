using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Stocks;
using CryptoDashboard.Infrastructure.Common;
using CryptoDashboard.Infrastructure.Prices;

namespace CryptoDashboard.Infrastructure.Stocks;

/// <summary>
/// The stock market files from the datafeed database. CryptoUpdater writes them into the "stocks" folder:
/// <c>StockFundamentals.txt.gz</c> lists the companies in rank order, and each company has its daily candles in
/// <c>{SYMBOL}.txt.gz</c>. A company whose candle file is missing has no candles.
/// </summary>
public sealed class EmbeddedStockMarket : IStockMarket
{
    /// <summary>The name of the fundamentals file in the datafeed database.</summary>
    public const string FundamentalsResource = "stocks/StockFundamentals.txt.gz";

    private readonly Lazy<IReadOnlyList<Stock>> _stocks;

    public EmbeddedStockMarket()
    {
        _stocks = new Lazy<IReadOnlyList<Stock>>(() => Load());
    }

    public IReadOnlyList<Stock> Stocks => _stocks.Value;

    private static IReadOnlyList<Stock> Load()
    {
        using var reader = DataFeedStore.OpenText(FundamentalsResource);
        if (reader is null)
        {
            return [];
        }

        var rows = StockFundamentalsCsv.ReadRows(reader);

        var stocks = new List<Stock>();
        foreach (var row in rows.OrderBy(row => row.Rank))
        {
            stocks.Add(new Stock(row, ReadCandles(row.Symbol)));
        }

        return stocks;
    }

    private static IReadOnlyList<CoinPrice> ReadCandles(string symbol)
    {
        using var reader = DataFeedStore.OpenText($"stocks/{symbol}.txt.gz");
        if (reader is null)
        {
            return [];
        }
        return PriceHistoryCsv.ReadCandles(reader);
    }
}
