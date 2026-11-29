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

        services.AddSingleton<IAiTool, ListCoinsTool>();
        services.AddSingleton<IAiTool, GetLatestPriceTool>();
        services.AddSingleton<IAiTool, GetPriceChangeTool>();
        services.AddSingleton<IAiTool, GetPriceRangeTool>();
        services.AddSingleton<AssistantService>();
        services.AddSingleton<LivePriceService>();

        return services;
    }
}
