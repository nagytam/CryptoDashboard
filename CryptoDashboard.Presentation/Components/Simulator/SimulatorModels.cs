using System.Globalization;
using CryptoDashboard.Application.Simulation;
using CryptoDashboard.Charts;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.Components;

public enum StrategyKind
{
    BuyAndHold,
    SmaCrossover,
    RsiMeanReversion,
}

/// <summary>A simulation period: the days counted back from the latest price, or null for all the history.</summary>
public sealed record RangeOption(string Label, int? Days);

public static class SimulatorRanges
{
    public static readonly RangeOption[] All =
    [
        new("1M", 30),
        new("3M", 91),
        new("6M", 182),
        new("1Y", 365),
        new("3Y", 1095),
        new("All", null),
    ];
}

/// <summary>One row of the auto optimizer's results table.</summary>
public sealed record OptimizationRow(string Parameters, decimal FinalValue, decimal ReturnPercent, int TradeCount);

/// <summary>One strategy run over the selected period, with the points the chart plots for it.</summary>
public sealed record StrategyRun(StrategyKind Kind, string Name, string Color, SimulationResult Result)
{
    public IReadOnlyList<ChartPoint> Equity { get; } = Result.Equity.Select(ChartPoint.From).ToList();
    public IReadOnlyList<ChartPoint> Buys { get; } = Signals(Result, TradeSide.Buy);
    public IReadOnlyList<ChartPoint> Sells { get; } = Signals(Result, TradeSide.Sell);

    // A signal is drawn on the portfolio line at the value the portfolio had right after the trade.
    private static List<ChartPoint> Signals(SimulationResult result, TradeSide side) =>
        result.Trades.Where(t => t.Side == side)
            .Select(t => new ChartPoint(t.Date.ToDateTime(TimeOnly.MinValue), (double)t.PortfolioValue))
            .ToList();
}

/// <summary>The form values a result was calculated with. The result is stale when the form no longer matches.</summary>
public sealed record RunInputs(
    string Symbol,
    StrategyKind Strategy,
    decimal Investment,
    decimal FeePercent,
    int FastPeriod,
    int SlowPeriod,
    int RsiPeriod,
    decimal Oversold,
    decimal Overbought,
    RangeOption Range,
    DateOnly? From,
    DateOnly? To);

/// <summary>
/// The parameter fields of the simulator. The page owns one instance; the control panel binds its fields directly,
/// so a change made in the form is seen by the page at once.
/// </summary>
public sealed class SimulatorForm
{
    public string Symbol { get; set; } = "BTCUSDT";
    public StrategyKind Strategy { get; set; } = StrategyKind.SmaCrossover;
    public decimal Investment { get; set; } = 1000m;
    public decimal FeePercent { get; set; } = 0.1m;
    public int FastPeriod { get; set; } = 20;
    public int SlowPeriod { get; set; } = 50;
    public int RsiPeriod { get; set; } = 14;
    public decimal Oversold { get; set; } = 30m;
    public decimal Overbought { get; set; } = 70m;

    public RunInputs Snapshot(RangeOption range, DateOnly? from, DateOnly? to) => new(
        Symbol, Strategy, Investment, FeePercent, FastPeriod, SlowPeriod, RsiPeriod, Oversold, Overbought,
        range, from, to);
}

/// <summary>
/// Which strategies are drawn and which of their buy and sell signals are shown. Buy and hold is always drawn.
/// The page owns one instance, and the compare table and the chart both read it.
/// </summary>
public sealed class ChartVisibility
{
    private readonly Dictionary<StrategyKind, bool> _plotted = new()
    {
        [StrategyKind.SmaCrossover] = true,
        [StrategyKind.RsiMeanReversion] = true,
    };

    private readonly Dictionary<StrategyKind, bool> _signals = [];

    public bool IsPlotted(StrategyKind kind) => kind == StrategyKind.BuyAndHold || _plotted.GetValueOrDefault(kind);

    public bool IsSignalShown(StrategyKind kind) => IsPlotted(kind) && _signals.GetValueOrDefault(kind);

    /// <summary>Whether the signals checkbox of a strategy is ticked, regardless of whether the strategy is drawn.</summary>
    public bool SignalsChecked(StrategyKind kind) => _signals.GetValueOrDefault(kind);

    public void SetPlotted(StrategyKind kind, bool plotted) => _plotted[kind] = plotted;

    public void SetSignals(StrategyKind kind, bool shown) => _signals[kind] = shown;
}

/// <summary>Strategy labels and colours shared by the compare table and the chart.</summary>
public static class StrategyDisplay
{
    /// <summary>The strategies of the comparison, in table order. Buy and hold is always the benchmark line.</summary>
    public static readonly StrategyKind[] CompareOrder =
    [
        StrategyKind.SmaCrossover,
        StrategyKind.RsiMeanReversion,
        StrategyKind.BuyAndHold,
    ];

    public static readonly IReadOnlyDictionary<StrategyKind, string> Colors = new Dictionary<StrategyKind, string>
    {
        [StrategyKind.SmaCrossover] = "#1565d8",
        [StrategyKind.RsiMeanReversion] = "#0e7c86",
        [StrategyKind.BuyAndHold] = "#111111",
    };

    /// <summary>The strategy's name without its parameters, for labels that must not change with the settings.</summary>
    public static string ShortName(StrategyKind kind) => kind switch
    {
        StrategyKind.SmaCrossover => T("SMA crossover"),
        StrategyKind.RsiMeanReversion => T("RSI mean reversion"),
        _ => T("Buy and hold"),
    };

    /// <summary>The strategy's name with its parameters, in the current language.</summary>
    public static string DisplayName(ITradingStrategy strategy) => strategy switch
    {
        BuyAndHoldStrategy => T("Buy and hold"),
        SmaCrossoverStrategy sma => F("SMA crossover ({0}/{1})", sma.FastPeriod, sma.SlowPeriod),
        RsiMeanReversionStrategy rsi => F(
            "RSI mean reversion ({0}, {1}/{2})",
            rsi.Period,
            rsi.Oversold.ToString("0", CultureInfo.InvariantCulture),
            rsi.Overbought.ToString("0", CultureInfo.InvariantCulture)),
        _ => strategy.Name,
    };
}

/// <summary>Helpers for the form fields: the invalid-state class and the message under a field.</summary>
public static class SimulatorFields
{
    public static string InputClass(IReadOnlyDictionary<string, string> errors, string id, string baseClass) =>
        errors.ContainsKey(id) ? $"{baseClass} is-invalid" : baseClass;

    /// <summary>"true" when the input has a problem, so assistive technology announces it; otherwise null (no attribute).</summary>
    public static string? Invalid(IReadOnlyDictionary<string, string> errors, string id) =>
        errors.ContainsKey(id) ? "true" : null;

    /// <summary>The id of the message under an input, which the input refers to with aria-describedby; null when there is no message.</summary>
    public static string? ErrorId(IReadOnlyDictionary<string, string> errors, string id) =>
        errors.ContainsKey(id) ? MessageId(id) : null;

    /// <summary>The id of the message element under an input.</summary>
    public static string MessageId(string id) => $"{id}-error";
}
