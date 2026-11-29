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
    public const string GeminiNanoHeading = "gemini-nano-heading";
    public const string PriceHistoryHeading = "price-history-heading";
    public const string MarketCapHeading = "market-cap-heading";

    // Market capitalization page
    public const string MarketCapTotal = "market-cap-total";
    public const string MarketCapTable = "market-cap-table";
    public const string MarketCapShareBar = "market-cap-share-bar";
    public const string MarketCapShareLegend = "market-cap-share-legend";

    // Home page
    public const string CoinChartLink = "coin-chart-link";

    // Simulator
    public const string CompareTable = "compare-table";

    // Price history
    public const string PriceHistoryUpdated = "price-history-updated";
    public const string PriceHistoryTable = "price-history-table";
}
