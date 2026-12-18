namespace CryptoDashboard.Services;

/// <summary>
/// Stable identifiers for the elements that end-to-end tests locate, written to the <c>data-testid</c> attribute.
/// Tests select by these constants instead of visible text or accessible names, so copy and layout can change
/// without breaking them. The markup and the tests share these values, so they cannot drift apart.
/// </summary>
public static class TestIds
{
    public const string StoredDataNotice = "stored-data-notice";
    public const string SnapshotNotice = "snapshot-notice";
    public const string MenuFilter = "menu-filter";

    // Page headings
    public const string HomeHeading = "home-heading";
    public const string SimulatorHeading = "simulator-heading";
    public const string CoinHeading = "coin-heading";
    public const string AiModelHeading = "ai-model-heading";
    public const string AnalyticsNotice = "analytics-notice";
    public const string FreshnessNotice = "freshness-notice";
    public const string PriceHistoryHeading = "price-history-heading";
    public const string MarketCapHeading = "market-cap-heading";
    public const string SettingsHeading = "settings-heading";
    public const string PortfolioHeading = "portfolio-heading";
    public const string PortfolioCurrency = "portfolio-currency";
    public const string AlertsHeading = "alerts-heading";
    public const string AlertNotices = "alert-notices";
    public const string AlertToasts = "alert-toasts";
    public const string PortfolioAlertsSection = "portfolio-alerts-section";
    public const string PortfolioExportCsv = "portfolio-export-csv";
    public const string PortfolioCorrelationSection = "portfolio-correlation-section";
    public const string PortfolioCorrelationInstrument = "portfolio-correlation-instrument";
    public const string PortfolioCorrelationResult = "portfolio-correlation-result";
    public const string PortfolioCorrelationFindBest = "portfolio-correlation-find-best";
    public const string PortfolioConcentrationNotice = "portfolio-concentration-notice";
    public const string PortfolioRiskSection = "portfolio-risk-section";
    public const string PortfolioValueSection = "portfolio-value-section";
    public const string PortfolioReturnSection = "portfolio-return-section";
    public const string PortfolioRebalanceSection = "portfolio-rebalance-section";
    public const string PortfolioIncomeSection = "portfolio-income-section";
    public const string PortfolioIncomeForm = "portfolio-income-form";
    public const string RiskStatisticsHeading = "risk-statistics-heading";
    public const string RiskStatisticsTable = "risk-statistics-table";

    // AI model page
    public const string AiModelChecklistProgress = "ai-model-checklist-progress";
    public const string AiModelFacts = "ai-model-facts";
    public static string AiModelStep(string stepId) => $"ai-model-step-{stepId}";

    // Settings page
    public const string SettingsCoinsTab = "settings-coins-tab";
    public const string SettingsDataSourcesTab = "settings-data-sources-tab";
    public const string SettingsAppearanceTab = "settings-appearance-tab";
    public const string SettingsThemeList = "settings-theme-list";
    public const string SettingsDailySourceList = "settings-daily-source-list";
    public const string SettingsRealtimeSourceList = "settings-realtime-source-list";
    public const string SettingsMoneySupplySourceList = "settings-money-supply-source-list";
    public const string SettingsBlockSourceList = "settings-block-source-list";
    public const string SettingsMarketDataSourceList = "settings-market-data-source-list";
    public const string SettingsNationalDebtSourceList = "settings-national-debt-source-list";
    public const string SettingsInflationSourceList = "settings-inflation-source-list";
    public const string SettingsRiskFreeRateSourceList = "settings-risk-free-rate-source-list";
    public const string SettingsPillar3aSourceList = "settings-pillar-3a-source-list";
    public const string SettingsMortgageSourceList = "settings-mortgage-source-list";
    public const string SettingsRegulationSourceList = "settings-regulation-source-list";
    public const string SettingsBankCryptoPolicySourceList = "settings-bank-crypto-policy-source-list";
    public const string SettingsPensionFundRateSourceList = "settings-pension-fund-rate-source-list";
    public const string SettingsStockMarketSourceList = "settings-stock-market-source-list";
    public const string SettingsStockIndicesSourceList = "settings-stock-indices-source-list";
    public const string SettingsLargestHoldersSourceList = "settings-largest-holders-source-list";
    public const string SettingsCoinList = "settings-coin-list";
    public const string SettingsResetCoins = "settings-reset-coins";
    public const string SettingsResetSources = "settings-reset-sources";
    public const string SettingsResetTheme = "settings-reset-theme";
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

    // Crypto regulation page
    public const string RegulationHeading = "regulation-heading";
    public const string RegulationMap = "regulation-map";
    public const string RegulationLegend = "regulation-legend";
    public const string RegulationTable = "regulation-table";
    public const string RegulationAsOf = "regulation-as-of";
    public const string BankCryptoPolicyHeading = "bank-crypto-policy-heading";
    public const string BankCryptoPolicyAsOf = "bank-crypto-policy-as-of";
    public const string BankCryptoPolicyLegend = "bank-crypto-policy-legend";
    public const string BankCryptoPolicyCountrySelect = "bank-crypto-policy-country-select";
    public const string BankCryptoPolicyTable = "bank-crypto-policy-table";

    // Cryptographic algorithms pages
    public const string CryptoHeading = "crypto-heading";
    public const string CryptoAsOf = "crypto-as-of";
    public const string CryptoLegend = "crypto-legend";
    public const string CryptoTable = "crypto-table";
    public const string CryptoTimeline = "crypto-timeline";
    public const string CryptoCoinTable = "crypto-coin-table";
    public const string CryptoDetailHeading = "crypto-detail-heading";
    public const string CryptoDetailStatus = "crypto-detail-status";
    public const string CryptoExample = "crypto-example";

    // Consensus mechanisms page
    public const string ConsensusHeading = "consensus-heading";
    public const string ConsensusPowTable = "consensus-pow-table";
    public const string ConsensusPosTable = "consensus-pos-table";

    // Risk-free rate page
    public const string RiskFreeHeading = "risk-free-heading";
    public const string RiskFreeMap = "risk-free-map";
    public const string RiskFreeLegend = "risk-free-legend";
    public const string RiskFreeTable = "risk-free-table";
    public const string RiskFreeAsOf = "risk-free-as-of";
    public const string RiskFreeStale = "risk-free-stale";
    public const string PageError = "page-error";

    // Säule 3a page
    public const string Pillar3aHeading = "pillar-3a-heading";
    public const string Pillar3aAsOf = "pillar-3a-as-of";
    public const string Pillar3aStats = "pillar-3a-stats";
    public const string Pillar3aTable = "pillar-3a-table";
    public const string Pillar3aRelatedRates = "pillar-3a-related-rates";

    // Payment costs page
    public const string PaymentCostsHeading = "payment-costs-heading";
    public const string PaymentCostsAsOf = "payment-costs-as-of";
    public const string PaymentCostsCalculator = "payment-costs-calculator";
    public const string PaymentCostsResult = "payment-costs-result";
    public const string PaymentCostsPerPayment = "payment-costs-per-payment";
    public const string PaymentCostsPerYear = "payment-costs-per-year";
    public const string PaymentCostsEffective = "payment-costs-effective";
    public const string PaymentCostsComparisonTable = "payment-costs-comparison-table";
    // Mortgage rates page
    public const string MortgageHeading = "mortgage-rates-heading";
    public const string MortgageAsOf = "mortgage-rates-as-of";
    public const string MortgageTermSelect = "mortgage-rates-term";
    public const string MortgageStats = "mortgage-rates-stats";
    public const string MortgageTable = "mortgage-rates-table";
    public const string MortgageRelatedRates = "mortgage-rates-related-rates";
    public const string MortgageSaronCard = "mortgage-rates-saron-card";
    public const string MortgageSaronAsOf = "mortgage-rates-saron-as-of";
    public const string MortgageSaronTable = "mortgage-rates-saron-table";
    public const string PensionFundsHeading = "pension-funds-heading";
    public const string PensionFundsAsOf = "pension-funds-as-of";
    public const string PensionFundsStats = "pension-funds-stats";
    public const string PensionFundsBvgTable = "pension-funds-bvg-table";
    public const string PensionFundsAverageTable = "pension-funds-average-table";

    // Stock indices page
    public const string StockIndicesHeading = "stock-indices-heading";
    public const string StockIndicesMap = "stock-indices-map";
    public const string StockIndicesLegend = "stock-indices-legend";
    public const string StockIndicesTable = "stock-indices-table";
    public const string StockIndicesAsOf = "stock-indices-as-of";
    public const string StockIndicesTimeframeButtons = "stock-indices-timeframe-buttons";

    // Stock market page
    public const string StockMarketHeading = "stock-market-heading";
    public const string StockMarketEmpty = "stock-market-empty";
    public const string StockMarketTotal = "stock-market-total";
    public const string StockMarketTable = "stock-market-table";
    public const string StockMarketChartCard = "stock-market-chart-card";
    public const string StockMarketRangeButtons = "stock-market-range-buttons";
    public const string StockMarketChartSummary = "stock-market-chart-summary";
    public const string StockMarketChart = "stock-market-chart";
    public const string StockMarketDetails = "stock-market-details";
    public const string StockMarketCorrelationToggle = "stock-market-correlation-toggle";

    // Top correlations (stock market and currency pages)
    public const string TopCorrelations = "top-correlations";
    public const string TopCorrelationsPositive = "top-correlations-positive";
    public const string TopCorrelationsNegative = "top-correlations-negative";

    // Holders page (largest and institutional holders tabs)
    public const string HoldersHeading = "holders-heading";
    public const string HoldersLargestTab = "holders-largest-tab";
    public const string HoldersInstitutionalTab = "holders-institutional-tab";
    public const string LargestHoldersEmpty = "largest-holders-empty";
    public const string LargestHoldersCount = "largest-holders-count";
    public const string LargestHoldersTable = "largest-holders-table";
    public const string InstitutionalHoldersEmpty = "institutional-holders-empty";
    public const string InstitutionalHoldersTable = "institutional-holders-table";

    // Economy page
    public const string EconomyHeading = "economy-heading";
    public const string EconomyMoneyLatest = "economy-money-latest";
    public const string EconomyDebtLatest = "economy-debt-latest";
    public const string EconomyInflationLatest = "economy-inflation-latest";
    public const string EconomyOverlays = "economy-overlays";
    public const string EconomyRangeButtons = "economy-range-buttons";
    public const string EconomyChart = "economy-chart";
    public const string EconomyCorrelation = "economy-correlation";
    public const string EconomyYieldLatest = "economy-yield-latest";
    public const string EconomyRateCalendar = "economy-rate-calendar";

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
    public const string CoinExplorerLink = "coin-explorer-link";

    // Simulator
    public const string CompareTable = "compare-table";
    public const string SimulatorStale = "simulator-stale";
    public const string SimulatorEditsKept = "simulator-edits-kept";

    // Price history
    public const string PriceHistoryUpdated = "price-history-updated";
    public const string PriceHistoryTable = "price-history-table";

    // Currency converter page
    public const string CurrencyHeading = "currency-heading";
    public const string CurrencyLatestMode = "currency-latest-mode";
    public const string CurrencyHistoricalMode = "currency-historical-mode";
    public const string CurrencyAmount = "currency-amount";
    public const string CurrencyFrom = "currency-from";
    public const string CurrencyTo = "currency-to";
    public const string CurrencySwap = "currency-swap";
    public const string CurrencyDate = "currency-date";
    public const string CurrencyResult = "currency-result";
    public const string CurrencyRatesTable = "currency-rates-table";
    public const string CurrencyChartCurrencies = "currency-chart-currencies";
    public const string CurrencyChartRanges = "currency-chart-ranges";
    public const string CurrencyChart = "currency-chart";
    public const string CurrencyCorrelationToggle = "currency-correlation-toggle";

    public const string ExchangeSpreadHeading = "exchange-spread-heading";
    public const string ExchangeSpreadEmpty = "exchange-spread-empty";
    public const string ExchangeSpreadTable = "exchange-spread-table";
    public const string ExchangeSpreadRangeButtons = "exchange-spread-range-buttons";
    public const string ExchangeSpreadChart = "exchange-spread-chart";
    public const string RealReturnsHeading = "real-returns-heading";
    public const string RealReturnsEmpty = "real-returns-empty";
    public const string RealReturnsTable = "real-returns-table";
    public const string RealReturnsChart = "real-returns-chart";
    public const string CryptoMarketsHeading = "crypto-markets-heading";
    public const string CryptoMarketsEmpty = "crypto-markets-empty";
    public const string CryptoMarketsRangeButtons = "crypto-markets-range-buttons";
    public const string CryptoMarketsMatrix = "crypto-markets-matrix";
    public const string HalvingHeading = "halving-heading";
    public const string HalvingReward = "halving-reward";
    public const string HalvingNextDate = "halving-next-date";
    public const string HalvingIssued = "halving-issued";
    public const string HalvingAnnual = "halving-annual";
    public const string HalvingTable = "halving-table";
    public const string HalvingTotal = "halving-total";
    public const string StakingHeading = "staking-heading";
    public const string StakingOneYear = "staking-one-year";
    public const string StakingTenYear = "staking-ten-year";
    public const string StakingTable = "staking-table";
    public const string StakingOutdated = "staking-outdated";

    public const string BitcoinNetworkHeading = "bitcoin-network-heading";
    public const string BitcoinNetworkTable = "bitcoin-network-table";
    public const string BlockExplorerHeading = "block-explorer-heading";
    public const string BlockExplorerSource = "block-explorer-source";
    public const string BlockExplorerState = "block-explorer-state";
    public const string BlockExplorerWaiting = "block-explorer-waiting";
    public const string BlockExplorerTable = "block-explorer-table";
    public const string CryptoTaxHeading = "crypto-tax-heading";
    public const string CryptoTaxMap = "crypto-tax-map";
    public const string CryptoTaxDetail = "crypto-tax-detail";
    public const string CryptoTaxTable = "crypto-tax-table";

    public const string BitcoinMempoolHeading = "bitcoin-mempool-heading";
    public const string BitcoinMempoolTable = "bitcoin-mempool-table";
    public const string EthereumHeading = "ethereum-heading";
    public const string EthereumTable = "ethereum-table";
    public const string SupplyHeading = "supply-heading";
    public const string SupplyTable = "supply-table";
    public const string DerivativesHeading = "derivatives-heading";
    public const string DerivativesTable = "derivatives-table";
    public const string DerivativesRatios = "derivatives-ratios";
    public const string LiquidationsHeading = "liquidations-heading";
    public const string LiquidationsEmpty = "liquidations-empty";
    public const string LiquidationsTable = "liquidations-table";
    public const string LiquidationsHeatmap = "liquidations-heatmap";
    public const string CorrelationMatrixHeading = "correlation-matrix-heading";
    public const string CorrelationMatrixEmpty = "correlation-matrix-empty";
    public const string CorrelationMatrixTable = "correlation-matrix-table";
    public const string RainbowHeading = "rainbow-heading";
    public const string RainbowEmpty = "rainbow-empty";
    public const string RainbowPosition = "rainbow-position";
    public const string RainbowBands = "rainbow-bands";
    public const string FearGreedHeading = "fear-greed-heading";
    public const string FearGreedTable = "fear-greed-table";
    public const string StablecoinsHeading = "stablecoins-heading";
    public const string StablecoinsTable = "stablecoins-table";
    public const string SecurityHeading = "security-heading";
    public const string SecurityTable = "security-table";
    public const string EnergyHeading = "energy-heading";
    public const string EnergyTable = "energy-table";
    public const string HashPriceHeading = "hash-price-heading";
    public const string HashPriceChart = "hash-price-chart";
    public const string OptionsHeading = "options-heading";
    public const string OptionsCurrency = "options-currency";
    public const string SolanaHeading = "solana-heading";
    public const string SolanaChart = "solana-chart";
    public const string ChainTvlHeading = "chain-tvl-heading";
    public const string ChainTvlTable = "chain-tvl-table";
    public const string EtfHeading = "etf-heading";
    public const string EtfTable = "etf-table";
    public const string EtfFundDetail = "etf-fund-detail";
    public const string EtfFlowsHeading = "etf-flows-heading";
    public const string EtfFlowsTable = "etf-flows-table";
    public const string MiningHeading = "mining-heading";
    public const string BrowserNotifications = "browser-notifications";
    public const string MiningTable = "mining-table";

    // Paper money
    public const string PaperMoneyHeading = "paper-money-heading";
    public const string PaperMoneyCurrencyButton = "paper-money-currency-button";
    public const string PaperMoneyCurrencyName = "paper-money-currency-name";
    public const string PaperMoneyBrowser = "paper-money-browser";
    public const string PaperMoneyFlip = "paper-money-flip";
    public const string PaperMoneyHistorical = "paper-money-historical";
    public const string PaperMoneyThumb = "paper-money-thumb";
    public const string PaperMoneyDetails = "paper-money-details";
    public const string PaperMoneyChangeCard = "paper-money-change-card";
    public const string PaperMoneyAmount = "paper-money-amount";
    public const string PaperMoneyChangeTotal = "paper-money-change-total";
    public const string PaperMoneyNoChange = "paper-money-no-change";

    // Stock exchanges
    public const string StockExchangesHeading = "stock-exchanges-heading";
    public const string StockExchangesAsOf = "stock-exchanges-as-of";
    public const string StockExchangesSummary = "stock-exchanges-summary";
    public const string StockExchangesRegionButtons = "stock-exchanges-region-buttons";
    public const string StockExchangesTable = "stock-exchanges-table";
    public const string StockExchangesIndexTable = "stock-exchanges-index-table";

    // Bitcoin treasury companies
    public const string BitcoinTreasuriesHeading = "bitcoin-treasuries-heading";
    public const string BitcoinTreasuriesAsOf = "bitcoin-treasuries-as-of";
    public const string BitcoinTreasuriesSummary = "bitcoin-treasuries-summary";
    public const string BitcoinTreasuriesTable = "bitcoin-treasuries-table";

    // Quantum readiness of the coins
    public const string QuantumReadinessHeading = "quantum-readiness-heading";
    public const string QuantumReadinessAsOf = "quantum-readiness-as-of";
    public const string QuantumReadinessSummary = "quantum-readiness-summary";
    public const string QuantumReadinessList = "quantum-readiness-list";
    public const string QuantumReadinessCoin = "quantum-readiness-coin";
    public const string QuantumReadinessStage = "quantum-readiness-stage";
}
