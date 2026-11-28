namespace CryptoDashboard.Domain.Simulation;

/// <summary>The optimal parameters of both parameterised strategies for one coin.</summary>
public sealed record StrategyDefaults(SmaParameters SmaCrossover, RsiParameters RsiMeanReversion);

/// <summary>
/// The optimal default parameters of each strategy, per coin. They are the best sets from
/// <see cref="StrategyOptimizer"/>, which evaluates the full grid over the full price history, with an
/// initial investment of 1000 USD and a fee of 0.1% per trade (the simulator's form defaults). The fee is
/// part of the objective, so a different fee can give different optima.
/// <para>
/// These were calculated on the history embedded in this build (last update 2026-11-28, 2,424 to 2,524 days
/// per coin). They are stored here rather than computed on each run, and they must be recalculated when the
/// price history is updated. The optimum is fitted to past prices, so it describes what would have worked in
/// that history, not what will work next.
/// </para>
/// </summary>
public static class OptimalDefaults
{
    private static readonly IReadOnlyDictionary<string, StrategyDefaults> ByCoin = new Dictionary<string, StrategyDefaults>
    {
        ["BTCUSDT"] = new(new SmaParameters(2, 35), new RsiParameters(29, 30m, 85m)),
        ["ETHUSDT"] = new(new SmaParameters(28, 30), new RsiParameters(15, 25m, 90m)),
        ["SOLUSDT"] = new(new SmaParameters(13, 30), new RsiParameters(30, 40m, 85m)),
        ["XRPUSDT"] = new(new SmaParameters(4, 10), new RsiParameters(24, 40m, 70m)),
        ["ADAUSDT"] = new(new SmaParameters(11, 50), new RsiParameters(26, 30m, 85m)),
        ["DOGEUSDT"] = new(new SmaParameters(3, 35), new RsiParameters(16, 30m, 90m)),
    };

    /// <summary>The optimal defaults for a coin, identified by its trading pair (for example "BTCUSDT"), or null when none are stored.</summary>
    public static StrategyDefaults? For(string symbol) =>
        ByCoin.TryGetValue(symbol, out var defaults) ? defaults : null;

    /// <summary>Every coin that has stored defaults.</summary>
    public static IEnumerable<string> Symbols => ByCoin.Keys;
}
