using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Services;

/// <summary>
/// The current value of the portfolio, as the Portfolio page totals it: each holding is valued at its live price, or at
/// the latest daily close when there is no live tick. Only the holdings with a price are counted. Every place that
/// prices a holding at the current prices goes through here, so the pages and the alerts cannot disagree.
/// </summary>
public static class PortfolioValue
{
    /// <summary>The current price of one coin: its live tick when one is streamed, otherwise its latest daily close.</summary>
    public static HoldingPrice? Price(
        string symbol,
        IReadOnlyDictionary<string, CoinHistory> coinsBySymbol,
        IReadOnlyDictionary<string, LiveTick> live)
    {
        if (live.TryGetValue(symbol, out var tick))
        {
            return new HoldingPrice(tick.Price, null, IsLive: true);
        }

        return coinsBySymbol.TryGetValue(symbol, out var coin) && coin.Latest is { } latest
            ? new HoldingPrice(latest.Close, latest.Date)
            : null;
    }

    /// <summary>The current price of every held coin that has one.</summary>
    public static Dictionary<string, HoldingPrice> Prices(
        IEnumerable<Holding> holdings,
        IReadOnlyDictionary<string, CoinHistory> coinsBySymbol,
        IReadOnlyDictionary<string, LiveTick> live)
    {
        var prices = new Dictionary<string, HoldingPrice>(StringComparer.Ordinal);
        foreach (var symbol in holdings.Select(holding => holding.Symbol).Distinct(StringComparer.Ordinal))
        {
            if (Price(symbol, coinsBySymbol, live) is { } price)
            {
                prices[symbol] = price;
            }
        }

        return prices;
    }

    /// <summary>The value in USD, or null when no holding has a price.</summary>
    public static decimal? Current(
        IEnumerable<Holding> holdings,
        IReadOnlyDictionary<string, CoinHistory> coinsBySymbol,
        IReadOnlyDictionary<string, LiveTick> live)
    {
        var list = holdings.ToList();
        var summary = PortfolioValuation.Summarise(
            PortfolioValuation.Value(list, Prices(list, coinsBySymbol, live), null));
        return summary.PricedCount == 0 ? null : summary.Value;
    }

    /// <summary>
    /// The value in USD when every holding is streamed live, otherwise null. A percentage portfolio alert uses this
    /// for its reference and its checks, so both are on the same basis: a value that mixes live prices with daily
    /// closes would jump when the live prices arrive, and could fire an alert that nothing moved to meet.
    /// </summary>
    public static decimal? AllLive(IEnumerable<Holding> holdings, IReadOnlyDictionary<string, LiveTick> live)
    {
        var list = holdings.ToList();
        if (list.Count == 0 || list.Any(holding => !live.ContainsKey(holding.Symbol)))
        {
            return null;
        }

        return Current(list, new Dictionary<string, CoinHistory>(StringComparer.Ordinal), live);
    }
}
