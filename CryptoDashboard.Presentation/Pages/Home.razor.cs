using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;
using CryptoDashboard.Components;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class Home
{
    private IReadOnlyList<CoinHistory> _coins = [];
    private PriceSource? _historySource;
    private IReadOnlyList<SignalRow> _signals = [];
    private Dictionary<string, (NextSignal? Buy, NextSignal? Sell)> _nextSignals = [];
    private string _latestData = "n/a";
    private string _latestCandle = "n/a";

    private sealed record SignalRow(
        string CoinName,
        string CoinSymbol,
        string StrategyName,
        TradeSide Side,
        DateOnly Date,
        decimal Close,
        int DaysAgo);

    protected override async Task OnInitializedAsync()
    {
        var settings = await UserSettings.LoadAsync();
        _coins = DisplayedCoins.Selected(PriceHistory.Coins, settings.Coins);
        _historySource = DataSourceSelection.HistorySources(settings).FirstOrDefault();

        var newest = _coins.Select(c => c.Latest!.Date).DefaultIfEmpty().Max();
        var candleDate = newest == default ? "n/a" : PriceFormatting.Date(newest);
        _latestCandle = candleDate;

        _latestData = PriceHistory.LastUpdatedUtc is { } updated
            ? updated.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC"
            : $"daily candle of {candleDate}";

        _nextSignals = _coins.ToDictionary(c => c.Symbol, TradingSignals.NextBuyAndSellForOptimalDefaults);

        var coinsBySymbol = _coins.ToDictionary(c => c.Symbol);
        _signals = TradingSignals.LatestForOptimalDefaults(_coins)
            .Select(s =>
            {
                var coin = coinsBySymbol[s.Symbol];
                return new SignalRow(
                    coin.Name,
                    coin.CoinSymbol,
                    s.StrategyName,
                    s.Signal.Side,
                    s.Signal.Date,
                    s.Signal.Close,
                    coin.Latest!.Date.DayNumber - s.Signal.Date.DayNumber);
            })
            .ToList();
    }

    private int BuySignalCount => _signals.Count(s => s.Side == TradeSide.Buy);

    private int SellSignalCount => _signals.Count(s => s.Side == TradeSide.Sell);

    private static string CoinPageUrl(string symbol) => $"coin/{symbol}";

    private static string DaysAgoText(int days) => days switch
    {
        0 => "today",
        1 => "1 day ago",
        _ => $"{days} days ago",
    };
}
