using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Domain.Simulation;

public sealed record SmaParameters(int FastPeriod, int SlowPeriod);

public sealed record RsiParameters(int Period, decimal Oversold, decimal Overbought);

/// <summary>One evaluated parameter set and its outcome over the optimized period.</summary>
public sealed record OptimizationEntry<TParameters>(TParameters Parameters, decimal FinalValue, decimal ReturnPercent, int TradeCount);

/// <summary>The outcome of a search: how many sets were tried and the best ones, best first.</summary>
public sealed record OptimizationReport<TParameters>(int Evaluated, IReadOnlyList<OptimizationEntry<TParameters>> Top);

/// <summary>
/// Grid search. It evaluates every parameter set of a bounded, discretised search space (a full
/// multi-dimensional grid) and ranks them by final portfolio value. Ties go to the set that trades less.
/// The best set is the best of the grid on the history it was run on. That history is also the one it is judged
/// on, so the result is in-sample: it shows what would have worked in the past, and says nothing about a set that
/// was not chosen on that history.
/// </summary>
public static class StrategyOptimizer
{
    public const int TopCount = 5;

    // Give the browser a chance to repaint roughly every this many evaluations.
    private const int YieldEvery = 100;

    /// <summary>SMA crossover grid: fast 2–60 days, slow 10–250 days in steps of 5, slow longer than fast.</summary>
    public static IReadOnlyList<SmaParameters> SmaSearchSpace()
    {
        var space = new List<SmaParameters>();
        for (var fast = 2; fast <= 60; fast++)
        {
            for (var slow = 10; slow <= 250; slow += 5)
            {
                if (slow > fast)
                {
                    space.Add(new SmaParameters(fast, slow));
                }
            }
        }
        return space;
    }

    /// <summary>RSI grid: period 2–30 days, buy level 10–40 and sell level 60–90, both in steps of 5.</summary>
    public static IReadOnlyList<RsiParameters> RsiSearchSpace()
    {
        var space = new List<RsiParameters>();
        for (var period = 2; period <= 30; period++)
        {
            for (var oversold = 10m; oversold <= 40m; oversold += 5m)
            {
                for (var overbought = 60m; overbought <= 90m; overbought += 5m)
                {
                    space.Add(new RsiParameters(period, oversold, overbought));
                }
            }
        }
        return space;
    }

    public static Task<OptimizationReport<SmaParameters>> OptimizeSmaAsync(
        IReadOnlyList<CoinPrice> candles, DateOnly? from, decimal initialInvestment, decimal feeRate,
        Action<double>? onProgress = null) =>
        SearchAsync(
            SmaSearchSpace(),
            p => new SmaCrossoverStrategy(p.FastPeriod, p.SlowPeriod),
            candles, from, initialInvestment, feeRate, onProgress);

    public static Task<OptimizationReport<RsiParameters>> OptimizeRsiAsync(
        IReadOnlyList<CoinPrice> candles, DateOnly? from, decimal initialInvestment, decimal feeRate,
        Action<double>? onProgress = null) =>
        SearchAsync(
            RsiSearchSpace(),
            p => new RsiMeanReversionStrategy(p.Period, p.Oversold, p.Overbought),
            candles, from, initialInvestment, feeRate, onProgress);

    private static async Task<OptimizationReport<T>> SearchAsync<T>(
        IReadOnlyList<T> space,
        Func<T, ITradingStrategy> create,
        IReadOnlyList<CoinPrice> candles,
        DateOnly? from,
        decimal initialInvestment,
        decimal feeRate,
        Action<double>? onProgress)
    {
        var entries = new List<OptimizationEntry<T>>(space.Count);

        for (var i = 0; i < space.Count; i++)
        {
            var result = TradeSimulator.Run(candles, from, initialInvestment, feeRate, create(space[i]));
            entries.Add(new OptimizationEntry<T>(space[i], result.FinalValue, result.ReturnPercent, result.Trades.Count));

            if ((i + 1) % YieldEvery == 0)
            {
                onProgress?.Invoke((i + 1.0) / space.Count);
                await Task.Yield();
            }
        }

        onProgress?.Invoke(1);

        var top = entries
            .OrderByDescending(e => e.FinalValue)
            .ThenBy(e => e.TradeCount)
            .Take(TopCount)
            .ToList();

        return new OptimizationReport<T>(entries.Count, top);
    }
}
