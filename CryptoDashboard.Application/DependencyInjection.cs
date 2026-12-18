using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Banks;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.Forecasting;
using CryptoDashboard.Application.Holders;
using CryptoDashboard.Application.Institutions;
using CryptoDashboard.Application.PensionFunds;
using CryptoDashboard.Application.Pillar3a;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Regulation;
using CryptoDashboard.Application.RiskFree;
using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Application.Treasuries;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CryptoDashboard.Application;

public static class DependencyInjection
{
    /// <summary>Registers the application services. The ports they need (price history, chat model) come from the infrastructure layer.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services, AssistantOptions assistantOptions)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(assistantOptions);

        // The assistant and its tools read the daily source chosen in Settings, through the selected view of the history.
        services.AddSingleton<ActiveDailySource>();
        services.AddSingleton<SelectedDailyPriceHistory>();

        services.AddSingleton<IAiTool>(sp => new CurrentDateTool(sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IAiTool>(sp => new ListCoinsTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetLatestPriceTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetPriceChangeTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetPriceRangeTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));

        // The tools of the other data feeds: each reads the port the infrastructure layer provides for it.
        services.AddSingleton<IAiTool>(sp => new GetLivePriceTool(
            sp.GetRequiredService<LivePriceService>(), sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetPriceForecastTool(
            sp.GetRequiredService<IPriceForecaster>(), sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetConsumerPricesTool(sp.GetRequiredService<IConsumerPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetMoneySupplyTool(sp.GetRequiredService<IMoneySupplyHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetNationalDebtTool(sp.GetRequiredService<INationalDebtHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetTreasuryYieldsTool(sp.GetRequiredService<IRiskFreeRateHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetRiskStatisticsTool(
            sp.GetRequiredService<SelectedDailyPriceHistory>(), sp.GetRequiredService<IRiskFreeRateHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetReturnCorrelationTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetRateDecisionsTool(
            sp.GetRequiredService<IRateDecisionCalendar>(), sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IAiTool>(sp => new GetCountryRiskFreeRatesTool(sp.GetRequiredService<IRiskFreeRates>()));
        services.AddSingleton<IAiTool>(sp => new GetExchangeRateTool(sp.GetRequiredService<IExchangeRateHistory>()));
        services.AddSingleton<IAiTool>(sp => new ListStocksTool(sp.GetRequiredService<IStockMarket>()));
        services.AddSingleton<IAiTool>(sp => new GetStockTool(sp.GetRequiredService<IStockMarket>()));
        services.AddSingleton<IAiTool>(sp => new GetLargestHoldersTool(sp.GetRequiredService<ILargestHolders>()));
        services.AddSingleton<IAiTool>(sp => new GetInstitutionalHoldersTool(sp.GetRequiredService<IInstitutionalHolders>()));
        services.AddSingleton<IAiTool>(sp => new GetBitcoinTreasuryCompaniesTool(sp.GetRequiredService<IBitcoinTreasuryCompanies>()));
        services.AddSingleton<IAiTool>(sp => new GetCryptoRegulationTool(sp.GetRequiredService<ICryptoRegulationSurvey>()));
        services.AddSingleton<IAiTool>(sp => new GetBankCryptoPoliciesTool(sp.GetRequiredService<IBankCryptoPolicies>()));
        services.AddSingleton<IAiTool>(sp => new GetPillar3aRatesTool(sp.GetRequiredService<IPillar3aAccounts>()));
        services.AddSingleton<IAiTool>(sp => new GetPensionFundRatesTool(
            sp.GetRequiredService<IPensionFundRates>(), sp.GetRequiredService<TimeProvider>()));

        services.AddSingleton<AssistantService>(sp => new AssistantService(
            sp.GetRequiredService<IChatCompletionClient>(),
            sp.GetRequiredService<IEnumerable<IAiTool>>(),
            sp.GetRequiredService<AssistantOptions>(),
            sp.GetRequiredService<SelectedDailyPriceHistory>(),
            sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<LivePriceService>();
        services.AddSingleton<RealtimeSubscriptions>();

        return services;
    }
}
