namespace CryptoDashboard.Domain.Simulation;

/// <summary>The optimal parameters of both parameterised strategies for one coin.</summary>
public sealed record StrategyDefaults(SmaParameters SmaCrossover, RsiParameters RsiMeanReversion);

/// <summary>
/// The optimal default parameters of each strategy, per coin. They are the best sets from
/// <see cref="StrategyOptimizer"/>, which evaluates the full grid over the full price history, with an
/// initial investment of 1000 USD and a fee of 0.1% per trade (the simulator's form defaults). The fee is
/// part of the objective, so a different fee can give different optima.
/// <para>
/// These were calculated on the Yahoo Finance history embedded in this build: every candle from each coin's
/// first day to 2026-12-07 (2,301 to 4,465 candles per coin). BCH, DOT, TRX and LTC were added on 2026-12-04 with the same search.
/// On 2026-12-09 every set was rechecked against the simulator's corrected initial buy: only LTC's RSI set changed, because the history had been extended.
/// They are stored here rather than computed on each run, and they must be recalculated whenever the embedded history changes (no test checks this yet: a full
/// grid search takes about 35 seconds). The optimum is fitted to past prices, so it describes what would have worked
/// in that history, not what will work next.
/// </para>
/// </summary>
public static class OptimalDefaults
{
    private static readonly IReadOnlyDictionary<string, StrategyDefaults> ByCoin = new Dictionary<string, StrategyDefaults>
    {
        ["BTCUSDT"] = new(new SmaParameters(2, 35), new RsiParameters(23, 25m, 90m)),
        ["ETHUSDT"] = new(new SmaParameters(13, 20), new RsiParameters(9, 15m, 85m)),
        ["SOLUSDT"] = new(new SmaParameters(13, 30), new RsiParameters(30, 40m, 85m)),
        ["XRPUSDT"] = new(new SmaParameters(4, 10), new RsiParameters(9, 20m, 85m)),
        ["ADAUSDT"] = new(new SmaParameters(2, 20), new RsiParameters(26, 30m, 85m)),
        ["DOGEUSDT"] = new(new SmaParameters(3, 10), new RsiParameters(22, 30m, 90m)),
        ["BCHUSDT"] = new(new SmaParameters(3, 20), new RsiParameters(12, 25m, 80m)),
        ["DOTUSDT"] = new(new SmaParameters(13, 20), new RsiParameters(3, 25m, 65m)),
        ["TRXUSDT"] = new(new SmaParameters(11, 25), new RsiParameters(21, 40m, 80m)),
        ["LTCUSDT"] = new(new SmaParameters(16, 50), new RsiParameters(8, 15m, 80m)),
    };

    /// <summary>The optimal defaults for a coin, identified by its trading pair (for example "BTCUSDT"), or null when none are stored.</summary>
    public static StrategyDefaults? For(string symbol) =>
        ByCoin.TryGetValue(symbol, out var defaults) ? defaults : null;

    /// <summary>Every coin that has stored defaults.</summary>
    public static IEnumerable<string> Symbols => ByCoin.Keys;

    /// <summary>
    /// Whether the stored defaults apply to the given daily source. They were fitted only on the Yahoo Finance history,
    /// so for the Binance or Coinbase histories they describe other prices and must not be used as if they were fitted there.
    /// </summary>
    public static bool AppliesTo(string dailySource) =>
        string.Equals(dailySource, CryptoDashboard.Domain.Prices.PriceSources.YahooFinance.Name, StringComparison.Ordinal);
}
