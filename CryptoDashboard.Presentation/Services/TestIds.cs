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
    public const string SettingsDataSourceList = "settings-data-source-list";
    public const string SettingsCoinList = "settings-coin-list";
    public const string SettingsResetCoins = "settings-reset-coins";
    public const string SettingsStatus = "settings-status";

    // Market capitalization page
    public const string MarketCapTotal = "market-cap-total";
    public const string MarketCapTable = "market-cap-table";
    public const string MarketCapShareBar = "market-cap-share-bar";
    public const string MarketCapShareLegend = "market-cap-share-legend";
    public const string MarketCapHistoryChart = "market-cap-history-chart";
    public const string MarketCapRangeButtons = "market-cap-range-buttons";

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

    // Price history
    public const string PriceHistoryUpdated = "price-history-updated";
    public const string PriceHistoryTable = "price-history-table";
}
