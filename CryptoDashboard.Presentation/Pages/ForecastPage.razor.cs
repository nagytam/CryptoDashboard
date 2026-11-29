using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Forecasting;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Charts;
using CryptoDashboard.Domain.Forecasting;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class ForecastPage
{
    /// <summary>How many days of history the chart shows before the forecast.</summary>
    private const int HistoryChartDays = 180;

    private List<CoinHistory> _coins = [];
    private string _symbol = "";
    private int _horizon = ForecastRules.DefaultHorizonDays;
    private CoinHistory? _coin;
    private PriceForecast? _forecast;

    // The model trains in the browser's only thread, so it runs after the first render: the page shows at once,
    // and the forecast appears when training is done.
    private bool _training;
    private IReadOnlyList<ChartPoint> _history = [];
    private IReadOnlyList<ChartForecastPoint> _chartForecast = [];

    protected override async Task OnInitializedAsync()
    {
        // Only the coins selected in Settings, as on the prices page, the market cap page and the simulator.
        var settings = await UserSettings.LoadAsync();
        _coins = DisplayedCoins.Selected(PriceHistory.Coins, settings.Coins).ToList();
        if (_coins.Count == 0)
        {
            return;
        }

        _symbol = _coins[0].Symbol;
        _training = true;
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (!_training)
        {
            return;
        }

        _training = false;
        Recalculate();
        StateHasChanged();
    }

    private void Recalculate()
    {
        _coin = _coins.FirstOrDefault(coin => coin.Symbol == _symbol);
        _forecast = _coin is null ? null : Forecaster.Forecast(_coin, _horizon);

        _history = _coin is null
            ? []
            : _coin.Candles
                .TakeLast(HistoryChartDays)
                .Select(candle => new ChartPoint(candle.Date.ToDateTime(TimeOnly.MinValue), (double)candle.Close))
                .ToList();
        _chartForecast = _forecast is null
            ? []
            : _forecast.Points.Select(ChartForecastPoint.From).ToList();
    }

    private static decimal? PercentChange(decimal value, decimal reference) =>
        reference == 0 ? null : (value - reference) / reference * 100m;
}
