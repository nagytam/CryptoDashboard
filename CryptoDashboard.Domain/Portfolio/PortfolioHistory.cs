using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Portfolio;

/// <summary>The value of the portfolio in US dollars on one day.</summary>
public sealed record PortfolioValuePoint(DateOnly Date, decimal Value);

/// <summary>
/// The value of the current holdings over time. The holdings are taken as they are now, each valued on each day at its
/// close, or at the latest close before it, as on the valuation page. A holding bought after a day is left out of that
/// day, and a custom holding has no past price, so it is left out of every day. Amounts are not tracked over time, so
/// a sale or a purchase since the first day is not reflected.
/// </summary>
public static class PortfolioHistory
{
    /// <summary>The most days the series has. A longer history is sampled, so the chart stays light.</summary>
    public const int MaxPoints = 400;

    /// <summary>
    /// The value of the holdings from the first day any of them has a price (or its purchase date, when that is later) up
    /// to <paramref name="today"/>, at most <see cref="MaxPoints"/> days apart in sampling. Days with no priced holding
    /// are left out. Empty when no holding has a price history.
    /// </summary>
    public static IReadOnlyList<PortfolioValuePoint> Build(
        IReadOnlyList<Holding> holdings,
        IReadOnlyDictionary<string, CoinHistory> feed,
        IReadOnlyList<ExchangeRateHistory> rates,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(holdings);
        ArgumentNullException.ThrowIfNull(feed);

        var priced = holdings
            .Where(holding => !holding.IsCustom && feed.TryGetValue(holding.Symbol, out var history) && history.Candles.Count > 0)
            .ToList();
        if (priced.Count == 0)
        {
            return [];
        }

        var first = priced.Min(holding => Earliest(holding, feed[holding.Symbol]));
        if (first > today)
        {
            return [];
        }

        var span = today.DayNumber - first.DayNumber;
        var step = Math.Max(1, (int)Math.Ceiling(span / (double)(MaxPoints - 1)));

        var days = new List<DateOnly>();
        for (var day = first.DayNumber; day <= today.DayNumber; day += step)
        {
            days.Add(DateOnly.FromDayNumber(day));
        }

        if (days[^1] != today)
        {
            days.Add(today);
        }

        return days
            .Select(day => ValueOn(day, holdings, feed, rates))
            .OfType<PortfolioValuePoint>()
            .ToList();
    }

    private static DateOnly Earliest(Holding holding, CoinHistory history)
    {
        var firstCandle = history.Candles[0].Date;
        return holding.PurchaseDate is { } bought && bought > firstCandle ? bought : firstCandle;
    }

    // The value on a day, or null when no holding has a price that day.
    private static PortfolioValuePoint? ValueOn(
        DateOnly day,
        IReadOnlyList<Holding> holdings,
        IReadOnlyDictionary<string, CoinHistory> feed,
        IReadOnlyList<ExchangeRateHistory> rates)
    {
        var prices = new Dictionary<string, HoldingPrice>(StringComparer.Ordinal);
        foreach (var holding in holdings.Where(holding => !holding.IsCustom))
        {
            if (feed.TryGetValue(holding.Symbol, out var history) && PortfolioValuation.PriceOn(history, day) is { } price)
            {
                prices[HoldingRules.PriceKey(holding)] = price;
            }
        }

        var summary = PortfolioValuation.Summarise(PortfolioValuation.Value(holdings, prices, day, rates, day));
        return summary.PricedCount == 0 ? null : new PortfolioValuePoint(day, summary.Value);
    }
}
