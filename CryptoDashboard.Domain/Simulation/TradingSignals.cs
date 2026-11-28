using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Simulation;

/// <summary>
/// A buy or sell signal: the strategy changed its decision at this day's close. The simulator executes it
/// at the next day's opening price.
/// </summary>
public sealed record TradingSignal(DateOnly Date, TradeSide Side, decimal Close);

/// <summary>The latest signal of one strategy on one coin.</summary>
public sealed record StrategySignal(string Symbol, string StrategyName, TradingSignal Signal);

public static class TradingSignals
{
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
            if (OptimalDefaults.For(coin.Symbol) is not { } defaults)
            {
                continue;
            }

            var strategies = new ITradingStrategy[]
            {
                new SmaCrossoverStrategy(defaults.SmaCrossover.FastPeriod, defaults.SmaCrossover.SlowPeriod),
                new RsiMeanReversionStrategy(defaults.RsiMeanReversion.Period, defaults.RsiMeanReversion.Oversold, defaults.RsiMeanReversion.Overbought),
            };

            foreach (var strategy in strategies)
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
}
