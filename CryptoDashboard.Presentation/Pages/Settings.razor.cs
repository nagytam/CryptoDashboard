using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Services;

namespace CryptoDashboard.Pages;

public partial class Settings
{
    private enum SettingsTab
    {
        Coins,
        DataSources,
    }

    private static readonly IReadOnlyList<DataSource> DailySources = DataSources.Of(DataSourceKind.Daily);
    private static readonly IReadOnlyList<DataSource> RealtimeOptions = DataSources.Of(DataSourceKind.Realtime);

    private SettingsTab _tab = SettingsTab.Coins;
    private bool _loaded;
    private IReadOnlyList<CoinHistory> _available = [];
    private HashSet<string> _selected = [];
    private string _dailySource = "";
    private string _realtimeSource = "";
    private bool _isDefault;
    private bool _sourcesAreDefault;
    private string _status = "";
    private string? _error;

    private static string InputId(DataSource source) =>
        (source.Kind == DataSourceKind.Daily ? "daily-" : "realtime-") + source.Name.Replace(' ', '-');

    protected override async Task OnInitializedAsync()
    {
        _available = PriceHistory.Coins.Where(c => c.Latest is not null).ToList();
        await LoadSettingsAsync();
        _loaded = true;
    }

    private async Task LoadSettingsAsync()
    {
        var settings = await UserSettings.LoadAsync();
        ApplySettings(settings);
    }

    private async Task ToggleCoinAsync(string symbol, bool isSelected)
    {
        var symbols = isSelected
            ? _selected.Append(symbol)
            : _selected.Where(s => s != symbol);
        await SaveAsync(AppSettings.Normalize(symbols, _dailySource, _realtimeSource));
    }

    private async Task SelectDailySourceAsync(string name) =>
        await SaveAsync(AppSettings.Normalize(_selected, name, _realtimeSource));

    private async Task SelectRealtimeSourceAsync(string name) =>
        await SaveAsync(AppSettings.Normalize(_selected, _dailySource, name));

    private async Task ResetCoinsAsync() =>
        await SaveAsync(AppSettings.Normalize(AppSettings.Defaults.Coins, _dailySource, _realtimeSource));

    private async Task ResetSourcesAsync() =>
        await SaveAsync(AppSettings.Normalize(_selected, AppSettings.Defaults.DailySource, AppSettings.Defaults.RealtimeSource));

    private async Task SaveAsync(AppSettings settings)
    {
        _error = null;
        if (!await UserSettings.SaveAsync(settings))
        {
            _error = "The browser would not store the setting, so it was not saved.";
            _status = "";
            return;
        }

        ApplySettings(settings);
        _status = "Saved in this browser.";
    }

    private void ApplySettings(AppSettings settings)
    {
        _selected = settings.Coins.ToHashSet();
        _dailySource = settings.DailySource;
        _realtimeSource = settings.RealtimeSource;
        _isDefault = _selected.SetEquals(AppSettings.Defaults.Coins);
        _sourcesAreDefault = _dailySource == AppSettings.Defaults.DailySource
            && _realtimeSource == AppSettings.Defaults.RealtimeSource;
    }
}
