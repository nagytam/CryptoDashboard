using System.Globalization;
using System.Text;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Simulation;
using CryptoDashboard.Charts;
using CryptoDashboard.Components;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;
using CryptoDashboard.Services;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.PageModels;

/// <summary>
/// The state and the rules of the Trade simulator page, without any markup. It runs the strategies over the chosen
/// coin and period, optimizes their parameters, keeps the form in step with the stored optimal values, and reads and
/// writes the settings in the address bar. The page binds to its properties and calls its commands.
/// </summary>
public sealed class SimulatorPageModel(IPriceHistory priceHistory, SettingsStore settings, BrowserFiles files) : IDisposable
{
    private IReadOnlyList<CoinHistory> _coins = [];
    private string _dailySource = "";

    // The stored optimal values were fitted on the Yahoo Finance history only; they are applied to that source alone.
    private bool _optimalFitted;

    /// <summary>The coin whose optimal values the parameter fields last received, or null before the first load.</summary>
    private string? _fieldsFromCoin;

    private readonly Dictionary<StrategyKind, StrategyRun> _runs = [];
    private IReadOnlyList<ChartPoint> _priceSeries = [];
    private string _coinSymbol = "";
    private SimulationResult? _result;
    private SimulationResult? _benchmark;
    private SimulationMetrics? _metrics;
    private string _strategyName = "";
    private string? _error;
    private string? _exportError;
    private int _runId;
    private int _signalsVersion;
    private bool _linkReady;
    private List<OptimizationRow>? _optimizationRows;
    private int _optimizedCount;
    private RunInputs? _runInputs;

    /// <summary>The date fields whose text is not a date. Their last valid date is kept until a valid one is typed.</summary>
    private readonly HashSet<string> _unreadableDates = [];

    /// <summary>The address bar's current address, set by the page. Null in a context without an address bar.</summary>
    public Func<string>? CurrentUri { get; set; }

    /// <summary>Replaces the address bar's address without a history entry, set by the page.</summary>
    public Action<string>? ReplaceUrl { get; set; }

    /// <summary>Raised when the state changes while an action is still running, such as the optimizer's progress.</summary>
    public event Action? Changed;

    public IReadOnlyList<CoinHistory> Coins => _coins;

    public SimulatorForm Form { get; } = new();

    public ChartVisibility Visibility { get; } = new();

    public RangeOption Range { get; private set; } = SimulatorRanges.All[3];

    public DateOnly? FromDate { get; private set; }

    public DateOnly? ToDate { get; private set; }

    public string DailySource => _dailySource;

    public bool OptimalFitted => _optimalFitted;

    /// <summary>True when a coin change left the edited parameters in place, so the notice is shown.</summary>
    public bool EditsKept { get; private set; }

    public bool Optimizing { get; private set; }

    public double Progress { get; private set; }

    public SimulationResult? Result => _result;

    public SimulationResult? Benchmark => _benchmark;

    public SimulationMetrics? Metrics => _metrics;

    public string StrategyName => _strategyName;

    public string? Error => _error;

    public string? ExportError => _exportError;

    public string CoinSymbol => _coinSymbol;

    public IReadOnlyList<ChartPoint> PriceSeries => _priceSeries;

    public IReadOnlyCollection<StrategyRun> Runs => _runs.Values;

    public int RunId => _runId;

    public int SignalsVersion => _signalsVersion;

    public List<OptimizationRow>? OptimizationRows => _optimizationRows;

    public int OptimizedCount => _optimizedCount;

    /// <summary>The coin the form is set to, or null when it is not in the list.</summary>
    public CoinHistory? SelectedCoin => _coins.FirstOrDefault(c => c.Symbol == Form.Symbol);

    /// <summary>The label of the form's strategy, in the current language.</summary>
    public string StrategyLabel => Form.Strategy == StrategyKind.SmaCrossover ? T("SMA crossover") : T("RSI mean reversion");

    /// <summary>True when a result is shown but the form has changed since it was calculated.</summary>
    public bool IsResultStale => _result is not null && _runInputs != CurrentInputs();

    /// <summary>The problem with each input, keyed by the input's id. Empty when the simulation can run.</summary>
    public Dictionary<string, string> FieldErrors => SimulatorValidation.FieldErrors(new SimulatorFieldValues(
        Form.Investment,
        Form.FeePercent,
        Form.Strategy,
        Form.FastPeriod,
        Form.SlowPeriod,
        Form.RsiPeriod,
        Form.Oversold,
        Form.Overbought,
        _unreadableDates.Contains("sim-from"),
        _unreadableDates.Contains("sim-to"),
        FromDate,
        ToDate,
        SelectedCoin?.Candles.Count > 0 ? SelectedCoin.Candles[0].Date : null,
        SelectedCoin?.Latest?.Date));

    /// <summary>False when no price history is embedded in the build, so there is nothing to simulate.</summary>
    public bool HasCoins => _coins.Count > 0;

    /// <summary>Loads the settings, the coins and the address bar's settings, then runs the simulation once.</summary>
    public async Task LoadAsync()
    {
        var stored = await settings.LoadAsync();
        _dailySource = stored.DailySource;
        _optimalFitted = OptimalDefaults.AppliesTo(stored.DailySource);
        _coins = DisplayedCoins.Selected(priceHistory.CoinsFrom(stored.DailySource), stored.Coins);
        if (_coins.Count > 0 && !_coins.Any(c => c.Symbol == Form.Symbol))
        {
            Form.Symbol = _coins[0].Symbol;
        }

        ApplyLink();

        if (_coins.Count > 0)
        {
            Run();
        }

        _linkReady = true;
    }

    /// <summary>Fills the form's coin with the one the visitor picked, and the parameter fields with its optimal values when they are untouched.</summary>
    public void SelectCoin()
    {
        if (!_optimalFitted || OptimalDefaults.For(Form.Symbol) is null)
        {
            return;
        }

        var fieldsUntouched = _fieldsFromCoin is null
            || (OptimalDefaults.For(_fieldsFromCoin) is { } previous && FieldsHold(previous));

        if (fieldsUntouched)
        {
            ApplyOptimalDefaults();
        }
        else
        {
            EditsKept = true;
        }
    }

    /// <summary>Puts the stored optimal values back into the fields, after the user has changed them. Run starts the simulation.</summary>
    public void RestoreOptimalDefaults() => ApplyOptimalDefaults();

    public void SelectRange(RangeOption range)
    {
        Range = range;
        FromDate = null;
        ToDate = null;
        Run();
    }

    public void SetFromDate(string? text) => SetDate(text, "sim-from", date => FromDate = date);

    public void SetToDate(string? text) => SetDate(text, "sim-to", date => ToDate = date);

    public void ClearCustomDates()
    {
        FromDate = null;
        ToDate = null;
        _unreadableDates.Clear();
        Run();
    }

    public void SetPlotted((StrategyKind Kind, bool On) change) => Visibility.SetPlotted(change.Kind, change.On);

    /// <summary>
    /// Changing a signal toggles series visibility. The version changes with each change, so the page re-creates the
    /// chart (see <c>@key</c> on the chart): Syncfusion's in-place update of a live chart can throw during rendering.
    /// </summary>
    public void SetSignals((StrategyKind Kind, bool On) change)
    {
        Visibility.SetSignals(change.Kind, change.On);
        _signalsVersion++;
    }

    /// <summary>Runs every strategy of the comparison, and buy-and-hold, over the selected period.</summary>
    public void Run()
    {
        // Invalid input keeps the last result on screen, marked stale; the messages under the fields say what to fix.
        if (FieldErrors.Count > 0)
        {
            return;
        }

        ClearResult();

        var coin = SelectedCoin;
        if (coin?.Latest is not { } latest)
        {
            _error = T("No price history is available for this coin.");
            return;
        }

        try
        {
            var from = PeriodStart(latest);
            var candles = HistoryThroughEnd(coin);
            var fee = Form.FeePercent / 100m;
            _coinSymbol = coin.CoinSymbol;
            foreach (var kind in StrategyDisplay.CompareOrder)
            {
                var strategy = CreateStrategy(kind);
                var result = TradeSimulator.Run(candles, from, Form.Investment, fee, strategy);
                _runs[kind] = new StrategyRun(kind, StrategyDisplay.DisplayName(strategy), StrategyDisplay.Colors[kind], result);
            }

            // The coin's closing price over the same period as the portfolio lines, drawn on the right-hand axis.
            _priceSeries = PeriodCandles(coin, from)
                .Select(c => new ChartPoint(c.Date.ToDateTime(TimeOnly.MinValue), (double)c.Close))
                .ToList();

            ShowResult();
        }
        catch (ArgumentException ex)
        {
            _error = ex.Message;
        }
    }

    /// <summary>
    /// Searches the selected strategy's parameter grid over the selected coin and period, applies the best
    /// parameters to the form and runs the simulation with them.
    /// </summary>
    public async Task AutoOptimizeAsync()
    {
        if (FieldErrors.Count > 0)
        {
            return;
        }

        ClearResult();

        if (Form.Strategy == StrategyKind.BuyAndHold)
        {
            _error = T("Buy and hold has no parameters to optimize. Choose a strategy with parameters.");
            return;
        }

        var coin = SelectedCoin;
        if (coin?.Latest is not { } latest)
        {
            _error = T("No price history is available for this coin.");
            return;
        }

        Optimizing = true;
        Progress = 0;

        try
        {
            var from = PeriodStart(latest);
            var candles = HistoryThroughEnd(coin);
            var fee = Form.FeePercent / 100m;

            if (Form.Strategy == StrategyKind.SmaCrossover)
            {
                var report = await StrategyOptimizer.OptimizeSmaAsync(candles, from, Form.Investment, fee, OnProgress);
                Form.FastPeriod = report.Top[0].Parameters.FastPeriod;
                Form.SlowPeriod = report.Top[0].Parameters.SlowPeriod;
                _optimizedCount = report.Evaluated;
                _optimizationRows = report.Top.Select(e => new OptimizationRow(
                    F("Fast {0} / slow {1} days", e.Parameters.FastPeriod, e.Parameters.SlowPeriod),
                    e.FinalValue, e.ReturnPercent, e.TradeCount)).ToList();
            }
            else
            {
                var report = await StrategyOptimizer.OptimizeRsiAsync(candles, from, Form.Investment, fee, OnProgress);
                Form.RsiPeriod = report.Top[0].Parameters.Period;
                Form.Oversold = report.Top[0].Parameters.Oversold;
                Form.Overbought = report.Top[0].Parameters.Overbought;
                _optimizedCount = report.Evaluated;
                _optimizationRows = report.Top.Select(e => new OptimizationRow(
                    F(
                        "RSI {0} days, buy below {1}, sell above {2}",
                        e.Parameters.Period,
                        e.Parameters.Oversold.ToString("0", CultureInfo.InvariantCulture),
                        e.Parameters.Overbought.ToString("0", CultureInfo.InvariantCulture)),
                    e.FinalValue, e.ReturnPercent, e.TradeCount)).ToList();
            }

            var rows = _optimizationRows;
            Run();
            _optimizationRows = _error is null ? rows : null;
        }
        catch (ArgumentException ex)
        {
            _error = ex.Message;
        }
        finally
        {
            Optimizing = false;
        }
    }

    /// <summary>Saves the trades of the shown result as a CSV file, with a byte order mark so Excel reads the UTF-8.</summary>
    public async Task ExportTradesAsync()
    {
        if (_result is null)
        {
            return;
        }

        _exportError = null;
        var csv = SimulatedTradesExport.ToCsv(_coinSymbol, _result.Trades);
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        _exportError = await files.SaveFileAsync(SimulatedTradesExport.FileName(_coinSymbol), "text/csv", bytes);
    }

    /// <summary>
    /// Starts from the optimal values of the coin, then applies the settings the address bar carries: the coin, the
    /// strategy, the period and the parameters.
    /// </summary>
    private void ApplyLink()
    {
        var address = CurrentUri?.Invoke();
        var query = SimulatorLink.ParseQuery(address is null ? null : new Uri(address).Query);

        if (query.TryGetValue("coin", out var coin) && _coins.Any(c => c.Symbol == coin))
        {
            Form.Symbol = coin;
        }

        ApplyOptimalDefaults();

        if (query.TryGetValue("strategy", out var strategy))
        {
            Form.Strategy = strategy switch
            {
                "sma" => StrategyKind.SmaCrossover,
                "rsi" => StrategyKind.RsiMeanReversion,
                "buyhold" => StrategyKind.BuyAndHold,
                _ => Form.Strategy,
            };
        }

        if (query.TryGetValue("range", out var label) && SimulatorRanges.All.FirstOrDefault(r => r.Label == label) is { } range)
        {
            Range = range;
        }

        if (SimulatorLink.Decimal(query, "investment") is { } investment && investment > 0)
        {
            Form.Investment = investment;
        }

        if (SimulatorLink.Decimal(query, "fee") is { } fee && fee >= 0 && fee < 100)
        {
            Form.FeePercent = fee;
        }

        if (SimulatorLink.Int(query, "fast") is { } fast && fast >= 1)
        {
            Form.FastPeriod = fast;
        }

        if (SimulatorLink.Int(query, "slow") is { } slow && slow >= 2)
        {
            Form.SlowPeriod = slow;
        }

        if (SimulatorLink.Int(query, "rsi") is { } rsi && rsi >= 2)
        {
            Form.RsiPeriod = rsi;
        }

        if (SimulatorLink.Decimal(query, "oversold") is { } oversold && oversold >= 1 && oversold <= 99)
        {
            Form.Oversold = oversold;
        }

        if (SimulatorLink.Decimal(query, "overbought") is { } overbought && overbought >= 1 && overbought <= 99)
        {
            Form.Overbought = overbought;
        }
    }

    /// <summary>Writes the settings of the last run into the address bar, so the page can be bookmarked or shared.</summary>
    private void SyncUrl()
    {
        var current = CurrentUri?.Invoke();
        if (current is null)
        {
            return;
        }

        var query = SimulatorLink.BuildQuery(
        [
            new("coin", Form.Symbol),
            new("strategy", Form.Strategy switch
            {
                StrategyKind.SmaCrossover => "sma",
                StrategyKind.RsiMeanReversion => "rsi",
                _ => "buyhold",
            }),
            new("range", Range.Label),
            new("investment", SimulatorLink.Format(Form.Investment)),
            new("fee", SimulatorLink.Format(Form.FeePercent)),
            new("fast", Form.FastPeriod.ToString(CultureInfo.InvariantCulture)),
            new("slow", Form.SlowPeriod.ToString(CultureInfo.InvariantCulture)),
            new("rsi", Form.RsiPeriod.ToString(CultureInfo.InvariantCulture)),
            new("oversold", SimulatorLink.Format(Form.Oversold)),
            new("overbought", SimulatorLink.Format(Form.Overbought)),
        ]);

        var target = new Uri(current).GetLeftPart(UriPartial.Path) + query;
        if (target != current)
        {
            ReplaceUrl?.Invoke(target);
        }
    }

    /// <summary>Fills the parameter fields with the stored optimal values of the selected coin, when it has any.</summary>
    private void ApplyOptimalDefaults()
    {
        if (!_optimalFitted || OptimalDefaults.For(Form.Symbol) is not { } defaults)
        {
            return;
        }

        Form.FastPeriod = defaults.SmaCrossover.FastPeriod;
        Form.SlowPeriod = defaults.SmaCrossover.SlowPeriod;
        Form.RsiPeriod = defaults.RsiMeanReversion.Period;
        Form.Oversold = defaults.RsiMeanReversion.Oversold;
        Form.Overbought = defaults.RsiMeanReversion.Overbought;
        _fieldsFromCoin = Form.Symbol;
        EditsKept = false;
    }

    /// <summary>Whether the parameter fields currently hold exactly the given optimal values.</summary>
    private bool FieldsHold(StrategyDefaults defaults) =>
        defaults == new StrategyDefaults(
            new SmaParameters(Form.FastPeriod, Form.SlowPeriod),
            new RsiParameters(Form.RsiPeriod, Form.Oversold, Form.Overbought));

    /// <summary>
    /// An empty field clears the bound. Text that is not a date keeps the last valid date and shows a message under
    /// the field, instead of silently clearing the bound.
    /// </summary>
    private void SetDate(string? text, string id, Action<DateOnly?> assign)
    {
        text ??= "";
        if (text.Length == 0)
        {
            _unreadableDates.Remove(id);
            assign(null);
        }
        else if (ParseDate(text) is { } date)
        {
            _unreadableDates.Remove(id);
            assign(date);
        }
        else
        {
            _unreadableDates.Add(id);
        }

        Run();
    }

    private static DateOnly? ParseDate(string text) =>
        DateOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private RunInputs CurrentInputs() => Form.Snapshot(Range, FromDate, ToDate);

    /// <summary>Clears the result, the runs and the messages before a new calculation.</summary>
    private void ClearResult()
    {
        _runId++;
        _result = null;
        _benchmark = null;
        _metrics = null;
        _runs.Clear();
        _error = null;
        _optimizationRows = null;
    }

    /// <summary>Shows the runs of the form's strategy, with buy and hold as the benchmark, and saves the inputs they were run with.</summary>
    private void ShowResult()
    {
        _benchmark = _runs[StrategyKind.BuyAndHold].Result;
        _result = _runs[Form.Strategy].Result;
        _metrics = SimulationMetrics.For(_result);
        _strategyName = _runs[Form.Strategy].Name;
        _runInputs = CurrentInputs();
        if (_linkReady)
        {
            SyncUrl();
        }
    }

    private void OnProgress(double progress)
    {
        Progress = progress;
        Changed?.Invoke();
    }

    /// <summary>The first day of the period: the chosen From date, or the preset range counted back from the end.</summary>
    private DateOnly? PeriodStart(CoinPrice latest) =>
        SimulationPeriod.Start(latest.Date, FromDate, ToDate, Range.Days);

    /// <summary>
    /// The candles from the start of the history up to the chosen To date. The strategies are computed on all of
    /// them, so their indicators are warmed up before the period starts; the simulator begins trading at the period's start.
    /// </summary>
    private IReadOnlyList<CoinPrice> HistoryThroughEnd(CoinHistory coin) =>
        SimulationPeriod.ThroughEnd(coin.Candles, ToDate);

    /// <summary>The candles of the period, up to the chosen To date when there is one.</summary>
    private IReadOnlyList<CoinPrice> PeriodCandles(CoinHistory coin, DateOnly? from) =>
        SimulationPeriod.Between(coin.Candles, from, ToDate);

    private ITradingStrategy CreateStrategy(StrategyKind kind) => kind switch
    {
        StrategyKind.SmaCrossover => new SmaCrossoverStrategy(Form.FastPeriod, Form.SlowPeriod),
        StrategyKind.RsiMeanReversion => new RsiMeanReversionStrategy(Form.RsiPeriod, Form.Oversold, Form.Overbought),
        _ => new BuyAndHoldStrategy(),
    };

    public void Dispose() => Changed = null;
}
