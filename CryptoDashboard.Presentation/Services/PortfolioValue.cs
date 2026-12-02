using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Services;

/// <summary>
/// The current value of the portfolio, as the Portfolio page totals it: each holding is valued at its live price, or at
/// the latest daily close when there is no live tick. Only the holdings with a price are counted.
/// </summary>
public static class PortfolioValue
{
    /// <summary>The value in USD, or null when no holding has a price.</summary>
    public static decimal? Current(
        IEnumerable<Holding> holdings,
        IReadOnlyDictionary<string, CoinHistory> coinsBySymbol,
        IReadOnlyDictionary<string, LiveTick> live)
    {
        var list = holdings.ToList();
        var prices = new Dictionary<string, HoldingPrice>(StringComparer.Ordinal);
        foreach (var symbol in list.Select(holding => holding.Symbol).Distinct(StringComparer.Ordinal))
        {
            if (live.TryGetValue(symbol, out var tick))
            {
                prices[symbol] = new HoldingPrice(tick.Price, null, IsLive: true);
            }
            else if (coinsBySymbol.TryGetValue(symbol, out var coin) && coin.Latest is { } latest)
            {
                prices[symbol] = new HoldingPrice(latest.Close, latest.Date);
            }
        }

        var summary = PortfolioValuation.Summarise(PortfolioValuation.Value(list, prices, null));
        return summary.PricedCount == 0 ? null : summary.Value;
    }
}
