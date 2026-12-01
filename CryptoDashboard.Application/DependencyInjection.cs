using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Prices;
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

        services.AddSingleton<IAiTool>(sp => new ListCoinsTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetLatestPriceTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetPriceChangeTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));
        services.AddSingleton<IAiTool>(sp => new GetPriceRangeTool(sp.GetRequiredService<SelectedDailyPriceHistory>()));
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
