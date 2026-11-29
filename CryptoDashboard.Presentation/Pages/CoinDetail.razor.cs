using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Charts;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Components;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class CoinDetail
{
    private const int PageSize = 25;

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

    /// <summary>One daily candle with its change versus the previous day.</summary>
    private sealed record HistoryRow(DateTime Date, decimal Open, decimal High, decimal Low, decimal Close, decimal Volume, decimal? ChangePercent);

    [Parameter]
    public string Symbol { get; set; } = "";

    private CoinHistory? _coin;
    private CoinPrice? _latest;
    private decimal? _latestChange;
    private string _pageTitle = "Price history";

    // Full history in ascending date order, computed once per coin.
    private List<HistoryRow> _allRows = [];

    private RangeOption _selectedRange = Ranges[3];
    private List<HistoryRow> _windowRows = [];
    private PriceSource? _historySource;
    private List<ChartCandle> _chartData = [];
    private decimal? _rangeChange;
    private CoinPrice? _rangeHigh;
    private CoinPrice? _rangeLow;

    private int _page;
    private int PageCount => Math.Max(1, (int)Math.Ceiling(_windowRows.Count / (double)PageSize));
    private List<HistoryRow> _pageRows = [];

    protected override async Task OnInitializedAsync()
    {
        var settings = await UserSettings.LoadAsync();
        _historySource = DataSourceSelection.HistorySources(settings).FirstOrDefault();
    }

    protected override void OnParametersSet()
    {
        _coin = PriceHistory.Coins.FirstOrDefault(c =>
            string.Equals(c.Symbol, Symbol, StringComparison.OrdinalIgnoreCase) && c.Latest is not null);
        _latest = _coin?.Latest;
        _pageTitle = _coin is null ? "Price history" : $"{_coin.Name} price history";

        if (_coin is null)
        {
            return;
        }

        _allRows = BuildRows(_coin.Candles);
        _latestChange = _allRows[^1].ChangePercent;
        _page = 0;
        ApplyRange(_selectedRange);
    }

    private static List<HistoryRow> BuildRows(IReadOnlyList<CoinPrice> candles)
    {
        var rows = new List<HistoryRow>(candles.Count);
        for (var i = 0; i < candles.Count; i++)
        {
            var candle = candles[i];
            decimal? change = null;
            if (i > 0 && candles[i - 1].Close != 0)
            {
                change = (candle.Close - candles[i - 1].Close) / candles[i - 1].Close * 100m;
            }

            rows.Add(new HistoryRow(
                candle.Date.ToDateTime(TimeOnly.MinValue),
                candle.Open, candle.High, candle.Low, candle.Close, candle.Volume, change));
        }
        return rows;
    }

    private void SelectRange(RangeOption range)
    {
        ApplyRange(range);
        _page = 0;
        UpdatePage();
    }

    private void GoToPage(int page)
    {
        _page = Math.Clamp(page, 0, PageCount - 1);
        UpdatePage();
    }

    /// <summary>Recomputes the visible window, chart data and summary statistics for a range.</summary>
    private void ApplyRange(RangeOption range)
    {
        _selectedRange = range;
        if (_allRows.Count == 0)
        {
            return;
        }

        var latestDate = _allRows[^1].Date;
        var start = range.Days is { } days
            ? Math.Max(0, _allRows.FindIndex(r => r.Date >= latestDate.AddDays(-days)))
            : 0;

        _windowRows = _allRows.Skip(start).ToList();
        _chartData = _windowRows.Select(r => new ChartCandle(r.Date, (double)r.Open, (double)r.High, (double)r.Low, (double)r.Close, (double)r.Volume)).ToList();

        // Change is measured from the close before the window, or from the first open when the window starts at the beginning.
        var baseline = start > 0 ? _allRows[start - 1].Close : _allRows[start].Open;
        _rangeChange = baseline == 0 ? null : (_allRows[^1].Close - baseline) / baseline * 100m;

        var candles = _windowRows.Select(r => new CoinPrice(DateOnly.FromDateTime(r.Date), r.Open, r.High, r.Low, r.Close, r.Volume)).ToList();
        _rangeHigh = candles.MaxBy(c => c.High);
        _rangeLow = candles.MinBy(c => c.Low);

        UpdatePage();
    }

    private void UpdatePage()
    {
        _pageRows = _windowRows
            .AsEnumerable()
            .Reverse()
            .Skip(_page * PageSize)
            .Take(PageSize)
            .ToList();
    }
}
