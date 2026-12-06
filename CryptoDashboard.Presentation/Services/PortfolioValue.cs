using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Stocks;

namespace CryptoDashboard.Services;

/// <summary>
/// The current value of the portfolio, as the Portfolio page totals it. A coin is valued at its live price while the
/// realtime feed streams it, otherwise at its latest daily close. A known stock is valued at its latest close from the
/// stock data feed, and a custom holding at the price the user typed in, converted to US dollars at the latest exchange
/// rate. Only the holdings with a price are counted.
/// Every place that prices a holding at the current prices goes through here, so the pages and the alerts cannot disagree.
/// </summary>
public static class PortfolioValue
{
    private static readonly IReadOnlyDictionary<string, LiveTick> NoLiveTicks = new Dictionary<string, LiveTick>(StringComparer.Ordinal);

    /// <summary>
    /// The daily history each feed-priced symbol is valued from: every coin of the price history and every known stock
    /// of the stock market, by symbol. A stock is held as a history of its candles, so both are valued the same way.
    /// </summary>
    public static Dictionary<string, CoinHistory> Feed(IEnumerable<CoinHistory> coins, IEnumerable<Stock> stocks)
    {
        var feed = new Dictionary<string, CoinHistory>(StringComparer.Ordinal);
        foreach (var coin in coins)
        {
            feed[coin.Symbol] = coin;
        }

        foreach (var stock in stocks.Where(stock => stock.Latest is not null))
        {
            feed.TryAdd(stock.Symbol, new CoinHistory(stock.Symbol, stock.Name, stock.Candles));
        }

        return feed;
    }

    /// <summary>The current price of one coin: its live tick when one is streamed, otherwise its latest daily close.</summary>
    public static HoldingPrice? Price(
        string symbol,
        IReadOnlyDictionary<string, CoinHistory> feed,
        IReadOnlyDictionary<string, LiveTick> live)
    {
        if (live.TryGetValue(symbol, out var tick))
        {
            return new HoldingPrice(tick.Price, null, IsLive: true);
        }

        return feed.TryGetValue(symbol, out var history) && history.Latest is { } latest
            ? new HoldingPrice(latest.Close, latest.Date)
            : null;
    }

    /// <summary>
    /// The current price of one holding, in US dollars. A custom holding has its manual price, converted from its
    /// currency at the latest exchange rate in <paramref name="series"/>; a coin has its live tick when one is streamed;
    /// a stock has its latest close from the feed.
    /// </summary>
    public static HoldingPrice? Price(
        Holding holding,
        IReadOnlyDictionary<string, CoinHistory> feed,
        IReadOnlyDictionary<string, LiveTick> live,
        IReadOnlyList<ExchangeRateHistory> series)
    {
        if (holding.IsCustom)
        {
            return CustomPrice(holding, series);
        }

        if (holding.Kind != HoldingKind.Coin)
        {
            // Only coins are streamed, so a stock is always at its latest close.
            return Price(holding.Symbol, feed, NoLiveTicks);
        }

        return Price(holding.Symbol, feed, live);
    }

    // The manual price in US dollars at the latest rate, or null when there is no price or no rate to convert it with.
    private static HoldingPrice? CustomPrice(Holding holding, IReadOnlyList<ExchangeRateHistory> series)
    {
        if (holding.ManualPrice is not { } typed)
        {
            return null;
        }

        if (holding.Currency == CurrencyConversion.HubCurrency)
        {
            return new HoldingPrice(typed, null, IsManual: true);
        }

        var day = CurrencyConversion.LatestDate(series);
        var dollars = day is { } latest
            ? CurrencyConversion.ConvertAmount(series, typed, holding.Currency, CurrencyConversion.HubCurrency, latest)
            : null;
        return dollars is { } value ? new HoldingPrice(value, null, IsManual: true) : null;
    }

    /// <summary>The current price of every holding that has one, under <see cref="HoldingRules.PriceKey"/>.</summary>
    public static Dictionary<string, HoldingPrice> Prices(
        IEnumerable<Holding> holdings,
        IReadOnlyDictionary<string, CoinHistory> feed,
        IReadOnlyDictionary<string, LiveTick> live,
        IReadOnlyList<ExchangeRateHistory> series)
    {
        var prices = new Dictionary<string, HoldingPrice>(StringComparer.Ordinal);
        foreach (var holding in holdings)
        {
            if (Price(holding, feed, live, series) is { } price)
            {
                prices[HoldingRules.PriceKey(holding)] = price;
            }
        }

        return prices;
    }

    /// <summary>The value in USD, or null when no holding has a price.</summary>
    public static decimal? Current(
        IEnumerable<Holding> holdings,
        IReadOnlyDictionary<string, CoinHistory> feed,
        IReadOnlyDictionary<string, LiveTick> live,
        IReadOnlyList<ExchangeRateHistory> series)
    {
        var list = holdings.ToList();
        var summary = PortfolioValuation.Summarise(
            PortfolioValuation.Value(list, Prices(list, feed, live, series), null));
        return summary.PricedCount == 0 ? null : summary.Value;
    }

    /// <summary>
    /// The value in USD when every coin is streamed live, otherwise null. A percentage portfolio alert uses this for its
    /// reference and its checks, so both are on the same basis: a value that mixes a live coin price with its daily close
    /// would jump when the live price arrives, and could fire an alert that nothing moved to meet. Stocks and custom
    /// holdings have no live price, so they are counted at their current price, which only changes once a day or when the
    /// user edits it. A portfolio with no holdings has no value.
    /// </summary>
    public static decimal? AllLive(
        IEnumerable<Holding> holdings,
        IReadOnlyDictionary<string, CoinHistory> feed,
        IReadOnlyDictionary<string, LiveTick> live,
        IReadOnlyList<ExchangeRateHistory> series)
    {
        var list = holdings.ToList();
        if (list.Count == 0 || list.Any(holding => holding.Kind == HoldingKind.Coin && !live.ContainsKey(holding.Symbol)))
        {
            return null;
        }

        return Current(list, feed, live, series);
    }
}
