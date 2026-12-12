using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Network;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Services;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.PageModels;

/// <summary>The three tabs of the Settings page.</summary>
public enum SettingsTab
{
    Coins,
    DataSources,
    Appearance,
}

/// <summary>
/// The state and the rules of the Settings page, without any markup: the coins shown, the data sources, and the
/// theme. Each change is saved in this browser at once. The page binds to its properties and calls its commands.
/// </summary>
public sealed class SettingsPageModel(IPriceHistory priceHistory, SettingsStore settings, ThemeStore themeStore)
{
    public static readonly IReadOnlyList<AppTheme> ThemeOptions = [AppTheme.Default, AppTheme.Dark, AppTheme.Terminal];

    // The sources offered by each section. A section with one source shows only the first of them.
    public static readonly IReadOnlyList<DataSource> DailySources = DataSources.Of(DataSourceKind.Daily);
    public static readonly IReadOnlyList<DataSource> RealtimeSources = DataSources.Of(DataSourceKind.Realtime);
    public static readonly IReadOnlyList<DataSource> RegulationSources = DataSources.Of(DataSourceKind.Regulation);
    public static readonly IReadOnlyList<DataSource> BankCryptoPolicySources = DataSources.Of(DataSourceKind.BankCryptoPolicy);
    public static readonly IReadOnlyList<DataSource> PensionFundRateSources = DataSources.Of(DataSourceKind.PensionFundRates);
    public static readonly IReadOnlyList<DataSource> LargestHolderSources = DataSources.Of(DataSourceKind.LargestHolders);
    public static readonly IReadOnlyList<DataSource> MarketDataSources = DataSources.Of(DataSourceKind.MarketData);
    public static readonly IReadOnlyList<DataSource> BlockSources = BlockStreamSources.All.Take(1).ToList();
    public static readonly IReadOnlyList<DataSource> MoneySupplySources = Single(DataSourceKind.MoneySupply);
    public static readonly IReadOnlyList<DataSource> NationalDebtSources = Single(DataSourceKind.NationalDebt);
    public static readonly IReadOnlyList<DataSource> InflationSources = Single(DataSourceKind.Inflation);
    public static readonly IReadOnlyList<DataSource> RiskFreeRateSources = Single(DataSourceKind.RiskFreeRate);
    public static readonly IReadOnlyList<DataSource> Pillar3aSources = Single(DataSourceKind.Pillar3a);
    public static readonly IReadOnlyList<DataSource> MortgageSources = DataSources.Of(DataSourceKind.MortgageOfferings);
    public static readonly IReadOnlyList<DataSource> StockMarketSources = Single(DataSourceKind.StockMarket);
    public static readonly IReadOnlyList<DataSource> StockIndexSources = Single(DataSourceKind.StockIndices);

    private HashSet<string> _selected = [];
    private bool _sourcesAreDefault;
    private bool _isDefaultCoins;

    public SettingsTab Tab { get; set; } = SettingsTab.Coins;

    /// <summary>False until the stored settings are read, so the page shows a loading message until then.</summary>
    public bool Loaded { get; private set; }

    public AppTheme Theme { get; private set; } = AppTheme.Default;

    /// <summary>The coins that can be picked: those with a price history in the chosen daily source.</summary>
    public IReadOnlyList<CoinHistory> Available { get; private set; } = [];

    /// <summary>The settings as they are stored now.</summary>
    public AppSettings Current { get; private set; } = AppSettings.Defaults;

    /// <summary>The message shown after a successful save, or an empty text.</summary>
    public string Status { get; private set; } = "";

    /// <summary>The message shown when the browser refused a save, or null.</summary>
    public string? Error { get; private set; }

    /// <summary>True when the coin selection is the default one, so the reset button is off.</summary>
    public bool IsDefaultCoins => _isDefaultCoins;

    /// <summary>True when every data source is the default one, so the reset button is off.</summary>
    public bool SourcesAreDefault => _sourcesAreDefault;

    /// <summary>True when the coin is selected.</summary>
    public bool IsSelected(string symbol) => _selected.Contains(symbol);

    /// <summary>True when the coin is the only one selected, which must stay selected: a page without coins has nothing to show.</summary>
    public bool IsLastSelected(string symbol) => _selected.Count == 1 && _selected.Contains(symbol);

    /// <summary>The theme's name, in the current language.</summary>
    public static string ThemeName(AppTheme theme) => theme switch
    {
        AppTheme.Dark => T("Dark"),
        AppTheme.Terminal => T("Terminal (green)"),
        _ => T("Default"),
    };

    /// <summary>The theme's description, in the current language.</summary>
    public static string ThemeDescription(AppTheme theme) => theme switch
    {
        AppTheme.Dark => T("A dark background with light text."),
        AppTheme.Terminal => T("A black background with green text, in a monospace font."),
        _ => T("Light background with blue accents."),
    };

    /// <summary>The id of a source's radio input: unique per kind, so two sections can list the same source name.</summary>
    public static string InputId(DataSource source) =>
        KindPrefix(source.Kind) + source.Name.Replace(' ', '-');

    /// <summary>Reads the stored settings and the theme.</summary>
    public async Task LoadAsync()
    {
        var stored = await settings.LoadAsync();
        Apply(stored);
        Theme = await themeStore.LoadAsync();
        Loaded = true;
    }

    /// <summary>Selects the tab that the arrow keys, Home or End move to, as the ARIA tab pattern asks; null when the key does nothing.</summary>
    public SettingsTab? TabForKey(string key)
    {
        SettingsTab[] tabs = [SettingsTab.Coins, SettingsTab.DataSources, SettingsTab.Appearance];
        var index = Array.IndexOf(tabs, Tab);
        var next = key switch
        {
            "ArrowRight" => (index + 1) % tabs.Length,
            "ArrowLeft" => (index + tabs.Length - 1) % tabs.Length,
            "Home" => 0,
            "End" => tabs.Length - 1,
            _ => -1,
        };
        if (next < 0 || next == index)
        {
            return null;
        }

        Tab = tabs[next];
        return Tab;
    }

    public async Task SelectThemeAsync(AppTheme theme)
    {
        Error = null;
        if (!await themeStore.SaveAsync(theme))
        {
            Error = T("The browser would not store the setting, so it was not saved.");
            Status = "";
            return;
        }

        Theme = theme;
        Status = T("Saved in this browser.");
    }

    public async Task ToggleCoinAsync(string symbol, bool isSelected)
    {
        var symbols = isSelected
            ? _selected.Append(symbol)
            : _selected.Where(s => s != symbol);
        await SaveCoinsAsync(symbols);
    }

    public async Task ResetCoinsAsync() =>
        await SaveCoinsAsync(AppSettings.Defaults.Coins);

    public async Task SelectDailySourceAsync(string name) =>
        await SaveAsync(Current with { DailySource = name });

    public async Task SelectRealtimeSourceAsync(string name) =>
        await SaveAsync(Current with { RealtimeSource = name });

    public async Task SelectRegulationSourceAsync(string name) =>
        await SaveAsync(Current with { RegulationSource = name });

    public async Task SelectBankCryptoPolicySourceAsync(string name) =>
        await SaveAsync(Current with { BankCryptoPolicySource = name });

    public async Task SelectPensionFundRateSourceAsync(string name) =>
        await SaveAsync(Current with { PensionFundRateSource = name });

    /// <summary>Puts every data source back to its default. The coins and the theme are not changed.</summary>
    public async Task ResetSourcesAsync() =>
        await SaveAsync(Current with
        {
            DailySource = AppSettings.Defaults.DailySource,
            RealtimeSource = AppSettings.Defaults.RealtimeSource,
            MoneySupplySource = AppSettings.Defaults.MoneySupplySource,
            NationalDebtSource = AppSettings.Defaults.NationalDebtSource,
            InflationSource = AppSettings.Defaults.InflationSource,
            RegulationSource = AppSettings.Defaults.RegulationSource,
            RiskFreeRateSource = AppSettings.Defaults.RiskFreeRateSource,
            Pillar3aSource = AppSettings.Defaults.Pillar3aSource,
            BankCryptoPolicySource = AppSettings.Defaults.BankCryptoPolicySource,
            PensionFundRateSource = AppSettings.Defaults.PensionFundRateSource,
        });

    /// <summary>Saves the given coins with the sources as they are now, after the usual cleaning up.</summary>
    private async Task SaveCoinsAsync(IEnumerable<string> coins) =>
        await SaveAsync(AppSettings.Normalize(
            coins,
            Current.DailySource,
            Current.RealtimeSource,
            Current.MoneySupplySource,
            Current.NationalDebtSource,
            Current.InflationSource,
            Current.RegulationSource,
            Current.RiskFreeRateSource,
            Current.Pillar3aSource,
            Current.BankCryptoPolicySource,
            Current.PensionFundRateSource));

    private async Task SaveAsync(AppSettings updated)
    {
        Error = null;
        if (!await settings.SaveAsync(updated))
        {
            Error = T("The browser would not store the setting, so it was not saved.");
            Status = "";
            return;
        }

        Apply(updated);
        Status = T("Saved in this browser.");
    }

    private void Apply(AppSettings updated)
    {
        Current = updated;

        // The coins offered are those of the chosen daily source, so the list follows that choice.
        Available = priceHistory.CoinsFrom(updated.DailySource).Where(c => c.Latest is not null).ToList();
        _selected = updated.Coins.ToHashSet();
        _isDefaultCoins = _selected.SetEquals(AppSettings.Defaults.Coins);
        _sourcesAreDefault = updated.DailySource == AppSettings.Defaults.DailySource
            && updated.RealtimeSource == AppSettings.Defaults.RealtimeSource
            && updated.MoneySupplySource == AppSettings.Defaults.MoneySupplySource
            && updated.NationalDebtSource == AppSettings.Defaults.NationalDebtSource
            && updated.InflationSource == AppSettings.Defaults.InflationSource
            && updated.RegulationSource == AppSettings.Defaults.RegulationSource
            && updated.RiskFreeRateSource == AppSettings.Defaults.RiskFreeRateSource
            && updated.Pillar3aSource == AppSettings.Defaults.Pillar3aSource
            && updated.BankCryptoPolicySource == AppSettings.Defaults.BankCryptoPolicySource
            && updated.PensionFundRateSource == AppSettings.Defaults.PensionFundRateSource;
    }

    private static IReadOnlyList<DataSource> Single(DataSourceKind kind) => DataSources.Of(kind).Take(1).ToList();

    private static string KindPrefix(DataSourceKind kind) => kind switch
    {
        DataSourceKind.Daily => "daily-",
        DataSourceKind.Realtime => "realtime-",
        DataSourceKind.MoneySupply => "money-supply-",
        DataSourceKind.Inflation => "inflation-",
        DataSourceKind.Regulation => "regulation-",
        DataSourceKind.BankCryptoPolicy => "bank-crypto-policy-",
        DataSourceKind.PensionFundRates => "pension-fund-rates-",
        DataSourceKind.StockMarket => "stock-market-",
        _ => "national-debt-",
    };
}
