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
/// A next buy or sell level of one coin: the price at which tomorrow's close would bring the strategy's signal
/// threshold into reach. The simulator executes the signal at the following day's opening price.
/// </summary>
public sealed record NextSignal(string Symbol, string StrategyName, TradeSide Side, decimal TriggerClose, decimal CurrentClose)
{
    /// <summary>How far the trigger close is from the latest close, in percent (negative when below it).</summary>
    public decimal PercentFromCurrent => (TriggerClose - CurrentClose) / CurrentClose * 100m;
}

/// <summary>
/// The next levels of one coin's RSI mean reversion strategy, given whether it holds the coin at the latest close.
/// Only the level that would change the current position is set: the next buy while the strategy is out of the
/// market, the next sell while it holds the coin. The other side is null, because it cannot change the decision.
/// </summary>
public sealed record NextLevels(bool Holding, NextSignal? Buy, NextSignal? Sell);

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
    /// The next level that would change the decision of the coin's RSI mean reversion strategy, using its stored
    /// optimal parameters. While the strategy is out of the market, that is the next buy: the close at which RSI
    /// would fall to the oversold level, at or below the latest close. While it holds the coin, it is the next sell:
    /// the close at which RSI would rise to the overbought level, at or above it. A level already passed (RSI already
    /// beyond it) is null. Crossover strategies have no such level: their crossing price always lies on the side that
    /// contradicts one of the two.
    /// </summary>
    public static NextLevels NextLevelsForOptimalDefaults(CoinHistory coin)
    {
        ArgumentNullException.ThrowIfNull(coin);

        if (OptimalDefaults.For(coin.Symbol) is not { } defaults || coin.Latest is not { } latest || latest.Close <= 0m)
        {
            return new NextLevels(Holding: false, Buy: null, Sell: null);
        }

        var rsi = defaults.RsiMeanReversion;
        var strategy = new RsiMeanReversionStrategy(rsi.Period, rsi.Oversold, rsi.Overbought);
        var holding = strategy.DesiredPositions(coin.Candles)[^1];
        var closes = coin.Candles.Select(c => (double)c.Close).ToArray();
        var current = latest.Close;

        if (holding)
        {
            bool AboveOverbought(decimal close) => RsiAfter(closes, rsi.Period, close) > (double)rsi.Overbought;

            var sellPrice = Level(AboveOverbought, current, current * SearchLimitFactor);
            return new NextLevels(
                Holding: true,
                Buy: null,
                Sell: sellPrice is { } sell ? new NextSignal(coin.Symbol, strategy.Name, TradeSide.Sell, sell, current) : null);
        }

        bool BelowOversold(decimal close) => RsiAfter(closes, rsi.Period, close) < (double)rsi.Oversold;

        var buyPrice = Level(BelowOversold, current, 0m);
        return new NextLevels(
            Holding: false,
            Buy: buyPrice is { } buy ? new NextSignal(coin.Symbol, strategy.Name, TradeSide.Buy, buy, current) : null,
            Sell: null);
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

    /// <summary>The RSI after a candle that closes at the given price, following the stored closes.</summary>
    private static double RsiAfter(double[] closes, int period, decimal close)
    {
        var extended = new double[closes.Length + 1];
        closes.CopyTo(extended, 0);
        extended[^1] = (double)close;
        return Indicators.Rsi(extended, period)[^1];
    }

    /// <summary>
    /// The price, from <paramref name="current"/> toward <paramref name="limit"/>, at which <paramref name="reached"/>
    /// first becomes true, found by bisection. Null when it is already true at the current price or never becomes true
    /// before the limit. The reported price is one where it is true, so it lies on the far side of the current price.
    /// </summary>
    private static decimal? Level(Func<decimal, bool> reached, decimal current, decimal limit)
    {
        if (reached(current) || !reached(limit))
        {
            return null;
        }

        var unreached = current;
        var reachedPrice = limit;
        var tolerance = Math.Max(current * RelativeTolerance, 0.00000001m);
        while (Math.Abs(reachedPrice - unreached) > tolerance)
        {
            var middle = (unreached + reachedPrice) / 2m;
            if (reached(middle))
            {
                reachedPrice = middle;
            }
            else
            {
                unreached = middle;
            }
        }
        return reachedPrice;
    }
}
