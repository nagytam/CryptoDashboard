using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Risk;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>A holding of the portfolio with its daily price history, and its value in US dollars, which sets its weight.</summary>
public sealed record WeightedHistory(CoinHistory History, decimal Value);

/// <summary>How strongly two series move together, from the size of the correlation coefficient.</summary>
public enum CorrelationStrength
{
    VeryWeak,
    Weak,
    Moderate,
    Strong,
}

/// <summary>
/// The correlation between a new instrument and the current portfolio, kept free of UI code so it can be tested directly.
/// The portfolio is read as a basket of its current holdings, each weighted by its current value: the basket's return on
/// a day is the value-weighted average of the holdings' returns that day. Holdings with no price history (custom
/// holdings) and holdings with no value are left out.
/// </summary>
public static class PortfolioCorrelation
{
    /// <summary>The smallest absolute coefficient counted as weak; below it a correlation is very weak.</summary>
    public const decimal WeakFrom = 0.2m;

    /// <summary>The smallest absolute coefficient counted as moderate.</summary>
    public const decimal ModerateFrom = 0.4m;

    /// <summary>The smallest absolute coefficient counted as strong.</summary>
    public const decimal StrongFrom = 0.7m;

    /// <summary>
    /// The correlation of the instrument's daily returns with the portfolio basket's daily returns, over the dates both have
    /// a return for. When <paramref name="windowDays"/> is positive, only the days within that many days of the latest
    /// candle of any of the series are used; otherwise all days are used. The coefficient is null when there are too few
    /// shared dates, or when either series does not change over them.
    /// </summary>
    public static Correlation Correlate(IEnumerable<WeightedHistory> holdings, CoinHistory instrument, int? windowDays)
    {
        var weighted = holdings.Where(holding => holding.Value > 0m).ToList();
        var basket = BasketReturns(weighted);
        var instrumentReturns = RiskMeasures.DailyReturns(instrument.Candles);

        if (windowDays is { } days && days > 0)
        {
            var latest = weighted.Select(holding => holding.History)
                .Append(instrument)
                .Select(history => history.Latest?.Date)
                .OfType<DateOnly>()
                .DefaultIfEmpty()
                .Max();
            var start = latest.AddDays(-days);
            basket = basket.Where(point => point.Date > start).ToList();
            instrumentReturns = instrumentReturns.Where(point => point.Date > start).ToList();
        }

        return CorrelationStatistics.Between(basket, instrumentReturns.ToDictionary(point => point.Date, point => point.Return));
    }

    /// <summary>
    /// The instrument whose correlation with the portfolio is the lowest, that is the most negative, over the chosen period,
    /// and that correlation. Instruments whose correlation cannot be measured are skipped; null when none can be measured.
    /// When several are equally low, the first one in <paramref name="instruments"/> is taken.
    /// </summary>
    public static (CoinHistory Instrument, Correlation Correlation)? MostNegative(
        IEnumerable<WeightedHistory> holdings, IEnumerable<CoinHistory> instruments, int? windowDays)
    {
        var weighted = holdings.Where(holding => holding.Value > 0m).ToList();
        (CoinHistory Instrument, Correlation Correlation)? best = null;
        foreach (var instrument in instruments)
        {
            var correlation = Correlate(weighted, instrument, windowDays);
            if (correlation.Coefficient is not { } coefficient)
            {
                continue;
            }

            if (best is not { } current || coefficient < current.Correlation.Coefficient!.Value)
            {
                best = (instrument, correlation);
            }
        }

        return best;
    }

    /// <summary>
    /// The daily return of the basket: on each day, the value-weighted average of the returns of the holdings that have a
    /// return that day. A stock is only in the basket on its trading days, as it is in the correlation matrix.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Return)> BasketReturns(IEnumerable<WeightedHistory> holdings)
    {
        var sums = new Dictionary<DateOnly, (decimal Weighted, decimal Weight)>();
        foreach (var holding in holdings.Where(holding => holding.Value > 0m))
        {
            foreach (var (date, value) in RiskMeasures.DailyReturns(holding.History.Candles))
            {
                sums.TryGetValue(date, out var sum);
                sums[date] = (sum.Weighted + holding.Value * value, sum.Weight + holding.Value);
            }
        }

        return sums
            .OrderBy(pair => pair.Key)
            .Select(pair => (pair.Key, pair.Value.Weighted / pair.Value.Weight))
            .ToList();
    }

    /// <summary>How strong a coefficient is. A null coefficient is very weak.</summary>
    public static CorrelationStrength Strength(decimal? coefficient)
    {
        var size = Math.Abs(coefficient ?? 0m);
        if (size >= StrongFrom)
        {
            return CorrelationStrength.Strong;
        }

        if (size >= ModerateFrom)
        {
            return CorrelationStrength.Moderate;
        }

        return size >= WeakFrom ? CorrelationStrength.Weak : CorrelationStrength.VeryWeak;
    }
}
