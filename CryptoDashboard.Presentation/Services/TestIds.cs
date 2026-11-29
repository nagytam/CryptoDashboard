namespace CryptoDashboard.Services;

/// <summary>
/// Stable identifiers for the elements that end-to-end tests locate, written to the <c>data-testid</c> attribute.
/// Tests select by these constants instead of visible text or accessible names, so copy and layout can change
/// without breaking them. The markup and the tests share these values, so they cannot drift apart.
/// </summary>
public static class TestIds
{
    // Page headings
    public const string HomeHeading = "home-heading";
    public const string SimulatorHeading = "simulator-heading";
    public const string CoinHeading = "coin-heading";
    public const string AiModelHeading = "ai-model-heading";
    public const string PriceHistoryHeading = "price-history-heading";
    public const string MarketCapHeading = "market-cap-heading";
    public const string SettingsHeading = "settings-heading";

    // AI model page
    public const string AiModelChecklistProgress = "ai-model-checklist-progress";
    public const string AiModelFacts = "ai-model-facts";
    public static string AiModelStep(string stepId) => $"ai-model-step-{stepId}";

    // Settings page
    public const string SettingsCoinsTab = "settings-coins-tab";
    public const string SettingsDataSourcesTab = "settings-data-sources-tab";
    public const string SettingsDailySourceList = "settings-daily-source-list";
    public const string SettingsRealtimeSourceList = "settings-realtime-source-list";
    public const string SettingsMoneySupplySourceList = "settings-money-supply-source-list";
    public const string SettingsNationalDebtSourceList = "settings-national-debt-source-list";
    public const string SettingsCoinList = "settings-coin-list";
    public const string SettingsResetCoins = "settings-reset-coins";
    public const string SettingsResetSources = "settings-reset-sources";
    public const string SettingsStatus = "settings-status";

    // Live prices page
    public const string LivePricesHeading = "live-prices-heading";
    public const string LivePriceCoin = "live-price-coin";
    public const string LivePriceValue = "live-price-value";
    public const string LivePriceTime = "live-price-time";
    public const string LivePriceSource = "live-price-source";
    public const string LivePriceStatus = "live-price-status";
    public const string LivePriceChart = "live-price-chart";
    public const string LivePriceChartReset = "live-price-chart-reset";
    public const string LivePriceTicks = "live-price-ticks";
    public const string LivePriceNoTick = "live-price-no-tick";
    public const string LivePriceReconnect = "live-price-reconnect";

    // Market capitalization page
    public const string MarketCapTotal = "market-cap-total";
    public const string MarketCapTable = "market-cap-table";
    public const string MarketCapShareBar = "market-cap-share-bar";
    public const string MarketCapShareLegend = "market-cap-share-legend";
    public const string MarketCapHistoryChart = "market-cap-history-chart";
    public const string MarketCapHistoryEmpty = "market-cap-history-empty";
    public const string MarketCapRangeButtons = "market-cap-range-buttons";

    // Money supply page
    public const string MoneySupplyHeading = "money-supply-heading";
    public const string MoneySupplyLatest = "money-supply-latest";
    public const string MoneySupplyChange = "money-supply-change";
    public const string MoneySupplyHistoryChart = "money-supply-history-chart";
    public const string MoneySupplyOverlays = "money-supply-overlays";
    // National debt page
    public const string NationalDebtHeading = "national-debt-heading";
    public const string NationalDebtTotal = "national-debt-total";
    public const string NationalDebtYearChange = "national-debt-year-change";
    public const string NationalDebtChart = "national-debt-chart";
    public const string NationalDebtRangeButtons = "national-debt-range-buttons";
    public const string NationalDebtMoneyChart = "national-debt-money-chart";

    // Price forecast page
    public const string ForecastHeading = "forecast-heading";
    public const string ForecastCoin = "forecast-coin";
    public const string ForecastHorizon = "forecast-horizon";
    public const string ForecastExpected = "forecast-expected";
    public const string ForecastUnavailable = "forecast-unavailable";
    public const string ForecastTraining = "forecast-training";
    public const string ForecastTable = "forecast-table";

    // Home page
    public const string CoinChartLink = "coin-chart-link";

    // Simulator
    public const string CompareTable = "compare-table";
    public const string SimulatorStale = "simulator-stale";

    // Price history
    public const string PriceHistoryUpdated = "price-history-updated";
    public const string PriceHistoryTable = "price-history-table";
}
