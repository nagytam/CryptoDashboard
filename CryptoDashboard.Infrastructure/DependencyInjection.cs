using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.History;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Infrastructure.Assistant;
using CryptoDashboard.Infrastructure.Assistant.BrowserGeminiNano;
using CryptoDashboard.Infrastructure.Assistant.OpenAi;
using CryptoDashboard.Infrastructure.Economy;
using CryptoDashboard.Infrastructure.Export;
using CryptoDashboard.Infrastructure.Prices;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoDashboard.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the adapters for the application's ports, and selects the chat model by transport.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, GeminiNanoSettings settings)
    {
        services.AddSingleton<IPriceHistory, EmbeddedPriceHistory>();
        services.AddSingleton<IMoneySupplyHistory, EmbeddedMoneySupply>();
        services.AddSingleton<IPriceHistoryWorkbookWriter, OpenXmlPriceHistoryWorkbookWriter>();

        services.AddSingleton(settings);
        services.AddSingleton<BrowserGeminiNanoClient>();
        services.AddSingleton<IGeminiNanoBrowser>(sp => sp.GetRequiredService<BrowserGeminiNanoClient>());
        services.AddSingleton<OpenAiChatClient>(_ => new OpenAiChatClient(new HttpClient(), settings));
        services.AddSingleton<IChatCompletionClient>(sp => settings.Transport == GeminiNanoTransport.Browser
            ? sp.GetRequiredService<BrowserGeminiNanoClient>()
            : sp.GetRequiredService<OpenAiChatClient>());

        return services;
    }
}
