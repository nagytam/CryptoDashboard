namespace CryptoDashboard.Application.Prices;

/// <summary>A circulating supply that applies from the given day until the next entry of the same coin.</summary>
public sealed record DatedSupply(DateOnly From, decimal Supply);

/// <summary>
/// Circulating supply per coin, in coins, keyed by the trading-pair symbol. Market capitalization is the latest
/// close times this number.
/// </summary>
/// <remarks>
/// These are approximate, hand-maintained figures, not live data. Update them when the supply changes
/// materially. A coin without an entry is left off the market capitalization page.
/// </remarks>
public static class CirculatingSupply
{
    /// <summary>The current supply per coin. Used for the latest-day table only.</summary>
    public static readonly IReadOnlyDictionary<string, decimal> Default = new Dictionary<string, decimal>
    {
        ["BTCUSDT"] = 20_000_000m,
        ["ETHUSDT"] = 120_700_000m,
        ["SOLUSDT"] = 570_000_000m,
        ["XRPUSDT"] = 60_000_000_000m,
        ["ADAUSDT"] = 37_000_000_000m,
        ["DOGEUSDT"] = 151_000_000_000m,
    };

    /// <summary>
    /// The supply history per coin, oldest entry first. The market capitalization history uses only these figures.
    /// A coin without a history is left off the history chart: today's supply applied to past closes would be wrong
    /// for a coin whose supply has changed. No dated figures are stored yet, so the chart is empty until some are added.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<DatedSupply>> History =
        new Dictionary<string, IReadOnlyList<DatedSupply>>();
}
