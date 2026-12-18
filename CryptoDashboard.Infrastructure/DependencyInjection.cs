using CryptoDashboard.Application.AiModels;
using CryptoDashboard.Application.BitcoinNetwork;
using CryptoDashboard.Application.Commodities;
using CryptoDashboard.Application.Banks;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Forecasting;
using CryptoDashboard.Application.Holders;
using CryptoDashboard.Application.Institutions;
using CryptoDashboard.Application.PensionFunds;
using CryptoDashboard.Application.Pillar3a;
using CryptoDashboard.Application.History;
using CryptoDashboard.Application.Mortgages;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.RiskFree;
using CryptoDashboard.Application.Regulation;
using CryptoDashboard.Application.StockIndices;
using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Application.Mempool;
using CryptoDashboard.Application.Ethereum;
using CryptoDashboard.Application.Supply;
using CryptoDashboard.Application.Derivatives;
using CryptoDashboard.Application.Sentiment;
using CryptoDashboard.Application.Stablecoins;
using CryptoDashboard.Application.Security;
using CryptoDashboard.Infrastructure.AiModels.GeminiNano;
using CryptoDashboard.Infrastructure.BitcoinNetwork;
using CryptoDashboard.Infrastructure.BitcoinNetwork.Mempool;
using CryptoDashboard.Infrastructure.Commodities;
using CryptoDashboard.Infrastructure.Mempool;
using CryptoDashboard.Infrastructure.Ethereum;
using CryptoDashboard.Infrastructure.Supply;
using CryptoDashboard.Infrastructure.Derivatives;
using CryptoDashboard.Infrastructure.Sentiment;
using CryptoDashboard.Infrastructure.Stablecoins;
using CryptoDashboard.Infrastructure.Security;
using CryptoDashboard.Infrastructure.Banks;
using CryptoDashboard.Infrastructure.Assistant;
using CryptoDashboard.Infrastructure.Assistant.BrowserGeminiNano;
using CryptoDashboard.Infrastructure.Assistant.OpenAi;
using CryptoDashboard.Infrastructure.Economy;
using CryptoDashboard.Infrastructure.Export;
using CryptoDashboard.Infrastructure.Forecasting;
using CryptoDashboard.Infrastructure.Holders;
using CryptoDashboard.Infrastructure.Institutions;
using CryptoDashboard.Infrastructure.Mortgages;
using CryptoDashboard.Infrastructure.PensionFunds;
using CryptoDashboard.Infrastructure.Pillar3a;
using CryptoDashboard.Infrastructure.Prices;
using CryptoDashboard.Infrastructure.Prices.Binance;
using CryptoDashboard.Infrastructure.Prices.Coinbase;
using CryptoDashboard.Infrastructure.Prices.Kraken;
using CryptoDashboard.Infrastructure.Regulation;
using CryptoDashboard.Infrastructure.RiskFree;
using CryptoDashboard.Infrastructure.StockIndices;
using CryptoDashboard.Infrastructure.Stocks;
using Microsoft.Extensions.DependencyInjection;
using CryptoDashboard.Application.Chains;
using CryptoDashboard.Application.Etf;
using CryptoDashboard.Application.Mining;
using CryptoDashboard.Application.Solana;
using CryptoDashboard.Infrastructure.Chains;
using CryptoDashboard.Infrastructure.Etf;
using CryptoDashboard.Application.Quantum;
using CryptoDashboard.Application.Treasuries;
using CryptoDashboard.Infrastructure.Quantum;
using CryptoDashboard.Infrastructure.Treasuries;
using CryptoDashboard.Infrastructure.Mining;
using CryptoDashboard.Infrastructure.Solana;

namespace CryptoDashboard.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the adapters for the application's ports, and selects the chat model by transport.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, GeminiNanoSettings settings)
    {
        services.AddSingleton<IPriceHistory, EmbeddedPriceHistory>();
        services.AddSingleton<IRealtimePriceFeed, BinanceRealtimeFeed>();
        services.AddSingleton<IRealtimePriceFeed, CoinbaseRealtimeFeed>();
        services.AddSingleton<IRealtimePriceFeed, KrakenRealtimeFeed>();
        services.AddSingleton<IMoneySupplyHistory, EmbeddedMoneySupply>();
        services.AddSingleton<INationalDebtHistory, EmbeddedNationalDebt>();
        services.AddSingleton<IConsumerPriceHistory, EmbeddedConsumerPrices>();
        services.AddSingleton<IExchangeRateHistory, EmbeddedExchangeRates>();
        services.AddSingleton<IRiskFreeRateHistory, EmbeddedRiskFreeRates>();
        services.AddSingleton<IStockMarket, EmbeddedStockMarket>();
        services.AddSingleton<IStockIndices, EmbeddedStockIndices>();
        services.AddSingleton<ICommodityPrices, EmbeddedCommodityPrices>();
        services.AddSingleton<IBitcoinNetwork, EmbeddedBitcoinNetwork>();
        services.AddSingleton<IBitcoinMempool, EmbeddedBitcoinMempool>();
        services.AddSingleton<IEthereumNetwork, EmbeddedEthereumNetwork>();
        services.AddSingleton<ISolanaNetwork, EmbeddedSolanaNetwork>();
        services.AddSingleton<IChainTvl, EmbeddedChainTvl>();
        services.AddSingleton<IOptionsMarket, EmbeddedOptionsMarket>();
        services.AddSingleton<ISpotBitcoinEtfs, EmbeddedSpotBitcoinEtfs>();
        services.AddSingleton<ISpotBitcoinEtfHoldings, EmbeddedSpotBitcoinEtfHoldings>();
        services.AddSingleton<IBitcoinTreasuryCompanies, EmbeddedBitcoinTreasuryCompanies>();
        services.AddSingleton<IQuantumReadiness, EmbeddedQuantumReadiness>();
        services.AddSingleton<IMiningPools, EmbeddedMiningPools>();
        services.AddSingleton<IDifficultyAdjustments, EmbeddedDifficultyAdjustments>();
        services.AddSingleton<ICoinSupply, EmbeddedCoinSupply>();
        services.AddSingleton<IDerivatives, EmbeddedDerivatives>();
        services.AddSingleton<IDerivativeRatios, EmbeddedDerivativeRatios>();
        services.AddSingleton<ILiquidations, EmbeddedLiquidations>();
        services.AddSingleton<IFearGreedIndex, EmbeddedFearGreedIndex>();
        services.AddSingleton<IStablecoins, EmbeddedStablecoins>();
        services.AddSingleton<ISecurityIncidents, EmbeddedSecurityIncidents>();
        services.AddSingleton<IBitcoinBlockFeed, MempoolBlockFeed>();
        services.AddSingleton<ILargestHolders, EmbeddedLargestHolders>();
        services.AddSingleton<IInstitutionalHolders, EmbeddedInstitutionalHolders>();
        services.AddSingleton<IRateDecisionCalendar, StaticRateDecisionCalendar>();
        services.AddSingleton<ICryptoRegulationSurvey, EmbeddedCryptoRegulationSurvey>();
        services.AddSingleton<IRiskFreeRates, EmbeddedCountryRiskFreeRates>();
        services.AddSingleton<IPillar3aAccounts, EmbeddedPillar3aAccounts>();
        services.AddSingleton<IMortgageOfferings, EmbeddedMortgageOfferings>();
        services.AddSingleton<ISaronMortgageOfferings, EmbeddedSaronMortgageOfferings>();
        services.AddSingleton<IBankCryptoPolicies, EmbeddedBankCryptoPolicies>();
        services.AddSingleton<IPensionFundRates, EmbeddedPensionFundRates>();
        services.AddSingleton<IPriceHistoryWorkbookWriter, OpenXmlPriceHistoryWorkbookWriter>();
        services.AddSingleton<IPriceForecaster, MlNetPriceForecaster>();

        services.AddSingleton(settings);
        services.AddSingleton<BrowserGeminiNanoClient>();
        services.AddSingleton<IGeminiNanoBrowser>(sp => sp.GetRequiredService<BrowserGeminiNanoClient>());
        // The AI model the status page reports on. A new model is one more provider and one more line here.
        services.AddSingleton<IAiModelProvider, GeminiNanoAiModel>();
        services.AddSingleton<OpenAiChatClient>(_ => new OpenAiChatClient(new HttpClient(), settings));
        services.AddSingleton<IChatCompletionClient>(sp => settings.Transport == GeminiNanoTransport.Browser
            ? sp.GetRequiredService<BrowserGeminiNanoClient>()
            : sp.GetRequiredService<OpenAiChatClient>());

        return services;
    }
}
