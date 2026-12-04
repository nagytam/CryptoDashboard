namespace CryptoUpdater;

/// <summary>
/// Daily candles of a stock from the Yahoo Finance chart API. The symbol is the Yahoo ticker as it is, e.g. AAPL or BRK-B,
/// and the candles are in US dollars. A stock market is closed on weekends and holidays, so its candles have gaps.
/// </summary>
internal sealed class YahooStockCandleSource(HttpClient http) : ICandleSource
{
    public string Name => "Yahoo stocks";

    public bool TradesEveryDay => false;

    // The stocks have no earlier history than the start date, so no day is known in advance.
    public DateOnly? EarliestDay(string symbol) => null;

    public Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to) =>
        YahooCandleSource.FetchDailyCandlesAsync(http, symbol, from, to);
}
