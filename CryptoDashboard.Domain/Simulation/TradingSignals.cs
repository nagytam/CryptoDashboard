using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Simulation;

/// <summary>
/// A buy or sell signal: the strategy changed its decision at this day's close. The simulator executes it
/// at the next day's opening price.
/// </summary>
public sealed record TradingSignal(DateOnly Date, TradeSide Side, decimal Close);

/// <summary>The latest signal of one strategy on one coin.</summary>
public sealed record StrategySignal(string Symbol, string StrategyName, TradingSignal Signal);

/// <summary>
/// The next signal of one strategy on one coin: the close at which tomorrow's candle would change its decision.
/// The simulator executes it at the following day's opening price.
/// </summary>
public sealed record NextSignal(string Symbol, string StrategyName, TradeSide Side, decimal TriggerClose, decimal CurrentClose)
{
    /// <summary>How far the trigger close is from the latest close, in percent (negative when below it).</summary>
    public decimal PercentFromCurrent => (TriggerClose - CurrentClose) / CurrentClose * 100m;
}

public static class TradingSignals
{
    /// <summary>Relative precision of a trigger price: 0.0001% of the latest close.</summary>
    private const decimal RelativeTolerance = 0.000001m;

    /// <summary>How far a trigger is searched from the latest close: up to a tenfold move in one day.</summary>
    private const decimal SearchLimitFactor = 10m;

    /// <summary>
    /// The most recent change of the strategy's decision, or null when it never changed within the candles.
    /// A change to "invested" is a buy signal and a change to "out of the market" is a sell signal.
    /// </summary>
    public static TradingSignal? Latest(IReadOnlyList<CoinPrice> candles, ITradingStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(candles);
        ArgumentNullException.ThrowIfNull(strategy);

        var desired = strategy.DesiredPositions(candles);
        for (var i = desired.Count - 1; i >= 1; i--)
        {
            if (desired[i] != desired[i - 1])
            {
                return new TradingSignal(candles[i].Date, desired[i] ? TradeSide.Buy : TradeSide.Sell, candles[i].Close);
            }
        }
        return null;
    }

    /// <summary>
    /// The latest signal of each known strategy, using the stored optimal parameters, for every coin that has them.
    /// The list is sorted with the most recent signal first.
    /// </summary>
    public static IReadOnlyList<StrategySignal> LatestForOptimalDefaults(IEnumerable<CoinHistory> coins)
    {
        var signals = new List<StrategySignal>();
        foreach (var coin in coins)
        {
            foreach (var strategy in StrategiesWithOptimalDefaults(coin.Symbol))
            {
                if (Latest(coin.Candles, strategy) is { } signal)
                {
                    signals.Add(new StrategySignal(coin.Symbol, strategy.Name, signal));
                }
            }
        }

        return signals
            .OrderByDescending(s => s.Signal.Date)
            .ThenBy(s => s.Symbol, StringComparer.Ordinal)
            .ThenBy(s => s.StrategyName, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// The next signal of the strategy: the close at which tomorrow's candle would change the decision it has today.
    /// The price is found to within a tiny relative tolerance. Null when no close within a tenfold move, in either
    /// direction, would change the decision.
    /// </summary>
    public static NextSignal? Next(string symbol, IReadOnlyList<CoinPrice> candles, ITradingStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(candles);
        ArgumentNullException.ThrowIfNull(strategy);

        if (candles.Count == 0 || candles[^1].Close <= 0m)
        {
            return null;
        }

        var current = candles[^1].Close;
        var holding = strategy.DesiredPositions(candles)[^1];

        // Tomorrow's decision when tomorrow closes at the given price. Every strategy here is monotone in that price,
        // so the decision changes at a single price on each side of the latest close.
        bool Flips(decimal close) => DecisionAfter(candles, strategy, close) != holding;

        var triggers = new[]
        {
            Boundary(Flips, current, current * SearchLimitFactor),
            Boundary(Flips, current, 0m),
        }.OfType<decimal>().ToList();

        if (triggers.Count == 0)
        {
            return null;
        }

        var trigger = triggers.MinBy(price => Math.Abs(price - current));
        return new NextSignal(symbol, strategy.Name, holding ? TradeSide.Sell : TradeSide.Buy, trigger, current);
    }

    /// <summary>
    /// The coin's nearest next signal among its strategies with stored optimal parameters, or null when the coin has
    /// none or no strategy changes its decision within the search range.
    /// </summary>
    public static NextSignal? NearestNextForOptimalDefaults(CoinHistory coin)
    {
        ArgumentNullException.ThrowIfNull(coin);

        return StrategiesWithOptimalDefaults(coin.Symbol)
            .Select(strategy => Next(coin.Symbol, coin.Candles, strategy))
            .OfType<NextSignal>()
            .MinBy(signal => Math.Abs(signal.PercentFromCurrent));
    }

    private static IEnumerable<ITradingStrategy> StrategiesWithOptimalDefaults(string symbol)
    {
        if (OptimalDefaults.For(symbol) is not { } defaults)
        {
            yield break;
        }

        yield return new SmaCrossoverStrategy(defaults.SmaCrossover.FastPeriod, defaults.SmaCrossover.SlowPeriod);
        yield return new RsiMeanReversionStrategy(defaults.RsiMeanReversion.Period, defaults.RsiMeanReversion.Oversold, defaults.RsiMeanReversion.Overbought);
    }

    private static bool DecisionAfter(IReadOnlyList<CoinPrice> candles, ITradingStrategy strategy, decimal close)
    {
        var last = candles[^1];
        var extended = candles.Append(new CoinPrice(last.Date.AddDays(1), close, close, close, close, 0m)).ToList();
        return strategy.DesiredPositions(extended)[^1];
    }

    /// <summary>
    /// The price closest to <paramref name="current"/> on the way to <paramref name="limit"/> where
    /// <paramref name="flips"/> first becomes true, found by bisection. Null when it does not become true before the limit.
    /// </summary>
    private static decimal? Boundary(Func<decimal, bool> flips, decimal current, decimal limit)
    {
        if (flips(current))
        {
            return current;
        }

        if (!flips(limit))
        {
            return null;
        }

        var unflipped = current;
        var flipped = limit;
        var tolerance = Math.Max(current * RelativeTolerance, 0.00000001m);
        while (Math.Abs(flipped - unflipped) > tolerance)
        {
            var middle = (unflipped + flipped) / 2m;
            if (flips(middle))
            {
                flipped = middle;
            }
            else
            {
                unflipped = middle;
            }
        }
        return flipped;
    }
}
