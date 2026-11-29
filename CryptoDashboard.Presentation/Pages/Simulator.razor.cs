using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;
using CryptoDashboard.Services;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Charts;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;

namespace CryptoDashboard.Pages;

public partial class Simulator
{
    private enum StrategyKind
    {
        BuyAndHold,
        SmaCrossover,
        RsiMeanReversion,
    }

    private sealed record RangeOption(string Label, int? Days);

    private static readonly RangeOption[] Ranges =
    [
        new("1M", 30),
        new("3M", 91),
        new("6M", 182),
        new("1Y", 365),
        new("3Y", 1095),
        new("All", null),
    ];

    private IReadOnlyList<CoinHistory> _coins = [];
    private string _symbol = "BTCUSDT";
    private string _coinSymbol = "";
    private StrategyKind _strategy = StrategyKind.SmaCrossover;
    private decimal _investment = 1000m;
    private decimal _feePercent = 0.1m;
    private RangeOption _range = Ranges[3];
    private DateOnly? _fromDate;
    private DateOnly? _toDate;

    private int _fastPeriod = 20;
    private int _slowPeriod = 50;
    private int _rsiPeriod = 14;
    private decimal _oversold = 30m;
    private decimal _overbought = 70m;

    private sealed record OptimizationRow(string Parameters, decimal FinalValue, decimal ReturnPercent, int TradeCount);

    /// <summary>One strategy run over the selected period, with the points the chart plots for it.</summary>
    private sealed record StrategyRun(StrategyKind Kind, string Name, string Color, SimulationResult Result)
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

    /// <summary>The strategies of the comparison, in table order. Buy and hold is always the benchmark line.</summary>
    private static readonly StrategyKind[] CompareOrder =
    [
        StrategyKind.SmaCrossover,
        StrategyKind.RsiMeanReversion,
        StrategyKind.BuyAndHold,
    ];

    private static readonly Dictionary<StrategyKind, string> StrategyColors = new()
    {
        [StrategyKind.SmaCrossover] = "#1565d8",
        [StrategyKind.RsiMeanReversion] = "#0e7c86",
        [StrategyKind.BuyAndHold] = "#111111",
    };

    private readonly Dictionary<StrategyKind, StrategyRun> _runs = [];
    private IReadOnlyList<ChartPoint> _priceSeries = [];
    private readonly Dictionary<StrategyKind, bool> _plotted = new()
    {
        [StrategyKind.SmaCrossover] = true,
        [StrategyKind.RsiMeanReversion] = true,
    };
    private readonly Dictionary<StrategyKind, bool> _showSignals = [];

    private SimulationResult? _result;
    private SimulationResult? _benchmark;
    private string _strategyName = "";
    private string? _error;
    private int _runId;
    private bool _linkReady;

    private bool _optimizing;
    private double _progress;
    private List<OptimizationRow>? _optimizationRows;
    private int _optimizedCount;

    protected override async Task OnInitializedAsync()
    {
        var settings = await UserSettings.LoadAsync();
        _coins = DisplayedCoins.Selected(PriceHistory.Coins, settings.Coins);
        if (_coins.Count > 0 && !_coins.Any(c => c.Symbol == _symbol))
        {
            _symbol = _coins[0].Symbol;
        }

        ApplyLink();

        if (_coins.Count > 0)
        {
            Run();
        }

        _linkReady = true;
    }

    /// <summary>Starts from the optimal values of the coin, then applies any settings the address bar carries.</summary>
    private void ApplyLink()
    {
        var query = SimulatorLink.ParseQuery(new Uri(Navigation.Uri).Query);

        if (query.TryGetValue("coin", out var coin) && _coins.Any(c => c.Symbol == coin))
        {
            _symbol = coin;
        }

        ApplyOptimalDefaults();

        if (query.TryGetValue("strategy", out var strategy))
        {
            _strategy = strategy switch
            {
                "sma" => StrategyKind.SmaCrossover,
                "rsi" => StrategyKind.RsiMeanReversion,
                "buyhold" => StrategyKind.BuyAndHold,
                _ => _strategy,
            };
        }

        if (query.TryGetValue("range", out var label) && Ranges.FirstOrDefault(r => r.Label == label) is { } range)
        {
            _range = range;
        }

        if (SimulatorLink.Decimal(query, "investment") is { } investment && investment > 0)
        {
            _investment = investment;
        }

        if (SimulatorLink.Decimal(query, "fee") is { } fee && fee >= 0 && fee < 100)
        {
            _feePercent = fee;
        }

        if (SimulatorLink.Int(query, "fast") is { } fast && fast >= 1)
        {
            _fastPeriod = fast;
        }

        if (SimulatorLink.Int(query, "slow") is { } slow && slow >= 2)
        {
            _slowPeriod = slow;
        }

        if (SimulatorLink.Int(query, "rsi") is { } rsi && rsi >= 2)
        {
            _rsiPeriod = rsi;
        }

        if (SimulatorLink.Decimal(query, "oversold") is { } oversold && oversold >= 1 && oversold <= 99)
        {
            _oversold = oversold;
        }

        if (SimulatorLink.Decimal(query, "overbought") is { } overbought && overbought >= 1 && overbought <= 99)
        {
            _overbought = overbought;
        }
    }

    /// <summary>Writes the settings of the last run into the address bar, so the page can be bookmarked or shared.</summary>
    private void SyncUrl()
    {
        var query = SimulatorLink.BuildQuery(
        [
            new("coin", _symbol),
            new("strategy", _strategy switch
            {
                StrategyKind.SmaCrossover => "sma",
                StrategyKind.RsiMeanReversion => "rsi",
                _ => "buyhold",
            }),
            new("range", _range.Label),
            new("investment", SimulatorLink.Format(_investment)),
            new("fee", SimulatorLink.Format(_feePercent)),
            new("fast", _fastPeriod.ToString(CultureInfo.InvariantCulture)),
            new("slow", _slowPeriod.ToString(CultureInfo.InvariantCulture)),
            new("rsi", _rsiPeriod.ToString(CultureInfo.InvariantCulture)),
            new("oversold", SimulatorLink.Format(_oversold)),
            new("overbought", SimulatorLink.Format(_overbought)),
        ]);

        var target = new Uri(Navigation.Uri).GetLeftPart(UriPartial.Path) + query;
        if (target != Navigation.Uri)
        {
            Navigation.NavigateTo(target, replace: true);
        }
    }

    /// <summary>Fills the parameter fields with the stored optimal values of the selected coin, when it has any.</summary>
    private void ApplyOptimalDefaults()
    {
        if (OptimalDefaults.For(_symbol) is not { } defaults)
        {
            return;
        }

        _fastPeriod = defaults.SmaCrossover.FastPeriod;
        _slowPeriod = defaults.SmaCrossover.SlowPeriod;
        _rsiPeriod = defaults.RsiMeanReversion.Period;
        _oversold = defaults.RsiMeanReversion.Oversold;
        _overbought = defaults.RsiMeanReversion.Overbought;
    }

    private void SelectRange(RangeOption range)
    {
        _range = range;
        _fromDate = null;
        _toDate = null;
        Run();
    }

    private void OnFromChanged(ChangeEventArgs e)
    {
        _fromDate = ParseDate(e.Value);
        Run();
    }

    private void OnToChanged(ChangeEventArgs e)
    {
        _toDate = ParseDate(e.Value);
        Run();
    }

    private void ClearCustomDates()
    {
        _fromDate = null;
        _toDate = null;
        Run();
    }

    private static DateOnly? ParseDate(object? value) =>
        DateOnly.TryParse(value?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    /// <summary>The first day of the period: the chosen From date, or the preset range counted back from the end.</summary>
    private DateOnly? PeriodStart(CoinPrice latest)
    {
        if (_fromDate is { } from)
        {
            return from;
        }

        var end = _toDate ?? latest.Date;
        return _range.Days is { } days ? end.AddDays(-days) : null;
    }

    /// <summary>The candles of the period, up to the chosen To date when there is one.</summary>
    private IReadOnlyList<CoinPrice> PeriodCandles(CoinHistory coin, DateOnly? from) =>
        coin.Candles
            .Where(c => from is not { } start || c.Date >= start)
            .Where(c => _toDate is not { } end || c.Date <= end)
            .ToList();

    private string _strategyLabel => _strategy == StrategyKind.SmaCrossover ? "SMA crossover" : "RSI mean reversion";

    /// <summary>The strategy's name without its parameters, for labels that must not change with the settings.</summary>
    private static string ShortName(StrategyKind kind) => kind switch
    {
        StrategyKind.SmaCrossover => "SMA crossover",
        StrategyKind.RsiMeanReversion => "RSI mean reversion",
        _ => "Buy and hold",
    };

    private bool IsPlotted(StrategyKind kind) => kind == StrategyKind.BuyAndHold || _plotted.GetValueOrDefault(kind);

    private bool IsSignalShown(StrategyKind kind) => IsPlotted(kind) && _showSignals.GetValueOrDefault(kind);

    private void SetPlotted(StrategyKind kind, bool plotted) => _plotted[kind] = plotted;

    private void SetSignals(StrategyKind kind, bool shown) => _showSignals[kind] = shown;

    /// <summary>Runs every strategy of the comparison, and buy-and-hold, over the selected period.</summary>
    private void Run()
    {
        _runId++;
        _result = null;
        _benchmark = null;
        _runs.Clear();
        _error = null;
        _optimizationRows = null;

        var coin = _coins.FirstOrDefault(c => c.Symbol == _symbol);
        if (coin?.Latest is not { } latest)
        {
            _error = "No price history is available for this coin.";
            return;
        }

        try
        {
            var from = PeriodStart(latest);
            var candles = PeriodCandles(coin, from);
            var fee = _feePercent / 100m;
            _coinSymbol = coin.CoinSymbol;
            foreach (var kind in CompareOrder)
            {
                var strategy = CreateStrategy(kind);
                var result = TradeSimulator.Run(candles, from, _investment, fee, strategy);
                _runs[kind] = new StrategyRun(kind, strategy.Name, StrategyColors[kind], result);
            }

            // The coin's closing price over the same period as the portfolio lines, drawn on the right-hand axis.
            _priceSeries = candles
                .Select(c => new ChartPoint(c.Date.ToDateTime(TimeOnly.MinValue), (double)c.Close))
                .ToList();

            _benchmark = _runs[StrategyKind.BuyAndHold].Result;
            _result = _runs[_strategy].Result;
            _strategyName = _runs[_strategy].Name;
            if (_linkReady)
            {
                SyncUrl();
            }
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
    private async Task AutoOptimizeAsync()
    {
        _runId++;
        _result = null;
        _benchmark = null;
        _error = null;
        _optimizationRows = null;

        if (_strategy == StrategyKind.BuyAndHold)
        {
            _error = "Buy and hold has no parameters to optimize. Choose a strategy with parameters.";
            return;
        }

        var coin = _coins.FirstOrDefault(c => c.Symbol == _symbol);
        if (coin?.Latest is not { } latest)
        {
            _error = "No price history is available for this coin.";
            return;
        }

        _optimizing = true;
        _progress = 0;

        try
        {
            var from = PeriodStart(latest);
            var candles = PeriodCandles(coin, from);
            var fee = _feePercent / 100m;
            void OnProgress(double p)
            {
                _progress = p;
                StateHasChanged();
            }

            if (_strategy == StrategyKind.SmaCrossover)
            {
                var report = await StrategyOptimizer.OptimizeSmaAsync(candles, from, _investment, fee, OnProgress);
                _fastPeriod = report.Top[0].Parameters.FastPeriod;
                _slowPeriod = report.Top[0].Parameters.SlowPeriod;
                _optimizedCount = report.Evaluated;
                _optimizationRows = report.Top.Select(e => new OptimizationRow(
                    $"Fast {e.Parameters.FastPeriod} / slow {e.Parameters.SlowPeriod} days",
                    e.FinalValue, e.ReturnPercent, e.TradeCount)).ToList();
            }
            else
            {
                var report = await StrategyOptimizer.OptimizeRsiAsync(candles, from, _investment, fee, OnProgress);
                _rsiPeriod = report.Top[0].Parameters.Period;
                _oversold = report.Top[0].Parameters.Oversold;
                _overbought = report.Top[0].Parameters.Overbought;
                _optimizedCount = report.Evaluated;
                _optimizationRows = report.Top.Select(e => new OptimizationRow(
                    $"RSI {e.Parameters.Period} days, buy below {e.Parameters.Oversold:0}, sell above {e.Parameters.Overbought:0}",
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
            _optimizing = false;
        }
    }

    /// <summary>The gain or loss of the strategy against buy and hold, in currency.</summary>
    private static decimal VersusBenchmark(SimulationResult result, SimulationResult benchmark) =>
        result.FinalValue - benchmark.FinalValue;

    private static string VersusBenchmarkText(SimulationResult result, SimulationResult benchmark)
    {
        var difference = VersusBenchmark(result, benchmark);
        return (difference >= 0 ? "+" : "-") + "$" + PriceFormatting.Price(Math.Abs(difference));
    }

    private ITradingStrategy CreateStrategy(StrategyKind kind) => kind switch
    {
        StrategyKind.SmaCrossover => new SmaCrossoverStrategy(_fastPeriod, _slowPeriod),
        StrategyKind.RsiMeanReversion => new RsiMeanReversionStrategy(_rsiPeriod, _oversold, _overbought),
        _ => new BuyAndHoldStrategy(),
    };
}
