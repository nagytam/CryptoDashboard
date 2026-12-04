namespace CryptoDashboard.Application.Prices;

/// <summary>A circulating supply that applies from the given day until the next entry of the same coin.</summary>
public sealed record DatedSupply(DateOnly From, decimal Supply);

/// <summary>
/// One circulating supply figure, in coins, with the date it was entered and where it came from.
/// <see cref="AsOf"/> is the date the figure was last set in this application, not the date of the underlying
/// data, which may be older.
/// </summary>
public sealed record SupplyFigure(decimal Supply, DateOnly AsOf, string Source);

/// <summary>
/// Circulating supply per coin, in coins, keyed by the trading-pair symbol. Market capitalization is the latest
/// close times this number.
/// </summary>
/// <remarks>
/// These are approximate, hand-maintained figures, not live data. Update them when the supply changes
/// materially, and set the date and source of each change. A coin without an entry is left off the market
/// capitalization page.
/// </remarks>
public static class CirculatingSupply
{
    /// <summary>A figure older than this many days is reported by <see cref="Outdated"/>.</summary>
    public const int MaxAgeDays = 90;

    private static readonly DateOnly Entered = new(2026, 11, 29);
    private const string HandMaintained = "Hand-maintained estimate; the original provider is not recorded";

    /// <summary>The current supply per coin, with its date and source. Used for the latest-day table only.</summary>
    public static readonly IReadOnlyDictionary<string, SupplyFigure> Default = new Dictionary<string, SupplyFigure>
    {
        ["BTCUSDT"] = new(20_000_000m, Entered, HandMaintained),
        ["ETHUSDT"] = new(120_700_000m, Entered, HandMaintained),
        ["SOLUSDT"] = new(570_000_000m, Entered, HandMaintained),
        ["XRPUSDT"] = new(60_000_000_000m, Entered, HandMaintained),
        ["ADAUSDT"] = new(37_000_000_000m, Entered, HandMaintained),
        ["DOGEUSDT"] = new(151_000_000_000m, Entered, HandMaintained),
        ["BCHUSDT"] = new(19_900_000m, Entered, HandMaintained),
        ["DOTUSDT"] = new(1_500_000_000m, Entered, HandMaintained),
        ["TRXUSDT"] = new(95_000_000_000m, Entered, HandMaintained),
        ["LTCUSDT"] = new(77_000_000m, Entered, HandMaintained),
    };

    /// <summary>The supply in coins per coin, without the dates and sources.</summary>
    public static readonly IReadOnlyDictionary<string, decimal> Quantities =
        Default.ToDictionary(pair => pair.Key, pair => pair.Value.Supply);

    /// <summary>
    /// The supply history per coin, oldest entry first. The market capitalization history uses only these figures.
    /// A coin without a history is left off the history chart: today's supply applied to past closes would be wrong
    /// for a coin whose supply has changed. No dated figures are stored yet, so the chart is empty until some are added.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<DatedSupply>> History =
        new Dictionary<string, IReadOnlyList<DatedSupply>>();

    /// <summary>The symbols whose figure was set more than <see cref="MaxAgeDays"/> days before the given day.</summary>
    public static IReadOnlyList<string> Outdated(DateOnly today) =>
        Default
            .Where(pair => today.DayNumber - pair.Value.AsOf.DayNumber > MaxAgeDays)
            .Select(pair => pair.Key)
            .ToList();
}
