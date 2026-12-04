using CryptoDashboard.Domain.StockIndices;

namespace CryptoUpdater;

/// <summary>
/// Daily candles of a stock market index from the Yahoo Finance chart API. The symbol is the index code of
/// <see cref="StockIndexCatalog"/>, e.g. GSPC, and it is mapped to its Yahoo ticker, e.g. ^GSPC. Index levels are in the
/// index's own currency, and a market is closed on weekends and holidays, so the candles have gaps.
/// </summary>
internal sealed class YahooIndexCandleSource(HttpClient http) : ICandleSource
{
    public string Name => "Yahoo indices";

    public bool TradesEveryDay => false;

    // The indices have no earlier history than the start date, so no day is known in advance.
    public DateOnly? EarliestDay(string symbol) => null;

    public Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to)
    {
        var index = StockIndexCatalog.All.Single(candidate => candidate.Code == symbol);
        return YahooCandleSource.FetchDailyCandlesAsync(http, index.YahooSymbol, from, to);
    }
}
