using CryptoDashboard.Domain.Commodities;

namespace CryptoUpdater;

/// <summary>
/// Daily candles of a commodity futures contract from the Yahoo Finance chart API. The symbol is the commodity code of
/// <see cref="CommodityCatalog"/>, e.g. GOLD, and it is mapped to its Yahoo ticker, e.g. GC=F. Futures trade on weekdays,
/// so the candles have gaps on weekends and holidays.
/// </summary>
internal sealed class YahooCommodityCandleSource(HttpClient http) : ICandleSource
{
    public string Name => "Yahoo commodities";

    public bool TradesEveryDay => false;

    // The series has no earlier history than the start date, so no day is known in advance.
    public DateOnly? EarliestDay(string symbol) => null;

    public Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to)
    {
        var commodity = CommodityCatalog.Get(symbol);
        return YahooCandleSource.FetchDailyCandlesAsync(http, commodity.YahooSymbol, from, to);
    }
}
