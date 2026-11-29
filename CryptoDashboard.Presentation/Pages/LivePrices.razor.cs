using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class LivePrices
{
    private IReadOnlyList<CoinHistory> _coins = [];
    private IReadOnlyList<RealtimeSource> _sources = [];
    private string _symbol = "";
    private string _coinLabel = "";
    private LiveTick? _tick;
    private string _lastTick = "n/a";
    private bool _loaded;

    protected override async Task OnInitializedAsync()
    {
        // Only the coins selected in Settings, as on the other price pages.
        var settings = await UserSettings.LoadAsync();
        _coins = DisplayedCoins.Selected(PriceHistory.Coins, settings.Coins);
        _sources = DataSourceSelection.LiveSources(settings);
        _symbol = _coins.FirstOrDefault()?.Symbol ?? "";
        PriceFeed.Changed += OnLiveChanged;
        _loaded = true;

        Subscribe();
    }

    /// <summary>Streams the selected coin from the active realtime source, and shows what has arrived so far.</summary>
    private void Subscribe()
    {
        if (_symbol.Length == 0 || _sources.Count == 0)
        {
            PriceFeed.Stop();
        }
        else
        {
            PriceFeed.Subscribe([_symbol], _sources.Select(source => source.Name));
        }

        _coinLabel = _coins.FirstOrDefault(coin => coin.Symbol == _symbol) is { } coin
            ? $"{coin.Name} ({coin.CoinSymbol})"
            : "";
        ReadLatest();
    }

    private async Task OnCoinChangedAsync()
    {
        Subscribe();
        await InvokeAsync(StateHasChanged);
    }

    private void ReadLatest()
    {
        _tick = PriceFeed.Latest.TryGetValue(_symbol, out var tick) ? tick : null;
        _lastTick = _tick is null
            ? "n/a"
            : _tick.EventTimeUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC";
    }

    /// <summary>Raised on the thread that received a tick, so the update is marshalled back to the page.</summary>
    private void OnLiveChanged() => _ = InvokeAsync(() =>
    {
        ReadLatest();
        StateHasChanged();
    });

    private string StateLabel(string sourceName) =>
        PriceFeed.SourceStates.TryGetValue(sourceName, out var state)
            ? state switch
            {
                LiveFeedState.Live => "live",
                LiveFeedState.Connecting => "connecting",
                LiveFeedState.Failed => "connection failed",
                _ => "stopped",
            }
            : "stopped";

    private static string FormatPrice(decimal price) =>
        price.ToString(price >= 1 ? "#,0.00######" : "0.########", CultureInfo.InvariantCulture);

    public ValueTask DisposeAsync()
    {
        PriceFeed.Changed -= OnLiveChanged;
        // The streams are only for this page, so they close when the visitor leaves it.
        PriceFeed.Stop();
        return ValueTask.CompletedTask;
    }
}
