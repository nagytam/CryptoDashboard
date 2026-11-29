using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Charts;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class MarketCap
{
    private IReadOnlyList<CoinMarketCap> _rows = [];
    private List<ChartPoint> _allHistory = [];
    private List<ChartPoint> _history = [];
    private decimal _total;
    private string _latestCandle = "n/a";
    private string _latestData = "";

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

    private RangeOption _selectedRange = Ranges[3];

    // Colors for the market share bar and its legend, assigned in table order and repeated if there are more coins.
    private static readonly string[] SharePalette =
    [
        "#1565d8", "#c62828", "#1d7a35", "#b26a00",
        "#6a1b9a", "#00838f", "#ad1457", "#4e5d6c",
    ];

    protected override async Task OnInitializedAsync()
    {
        var settings = await UserSettings.LoadAsync();
        var coins = DisplayedCoins.Selected(PriceHistory.Coins, settings.Coins);

        _rows = MarketCapitalization.Compute(coins, CirculatingSupply.Default);
        _total = MarketCapitalization.Total(_rows);
        _allHistory = MarketCapitalization.History(coins, CirculatingSupply.Default)
            .Select(point => new ChartPoint(point.Date.ToDateTime(TimeOnly.MinValue), (double)point.Total))
            .ToList();
        ApplyRange(_selectedRange);

        var newest = coins
            .Where(c => c.Latest is not null)
            .Select(c => c.Latest!.Date)
            .DefaultIfEmpty()
            .Max();
        _latestCandle = newest == default ? "n/a" : PriceFormatting.Date(newest);
        _latestData = PriceHistory.LastUpdatedUtc is { } updated
            ? "Data updated " + updated.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " UTC"
            : "";
    }

    private void SelectRange(RangeOption range) => ApplyRange(range);

    /// <summary>Limits the chart to the days inside the range, counted back from the latest day in the history.</summary>
    private void ApplyRange(RangeOption range)
    {
        _selectedRange = range;
        if (_allHistory.Count == 0)
        {
            _history = [];
            return;
        }

        var latest = _allHistory[^1].Date;
        var start = range.Days is { } days
            ? Math.Max(0, _allHistory.FindIndex(p => p.Date >= latest.AddDays(-days)))
            : 0;
        _history = _allHistory.Skip(start).ToList();
    }
}
