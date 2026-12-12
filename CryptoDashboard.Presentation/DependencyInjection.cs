using CryptoDashboard.PageModels;
using CryptoDashboard.Services;
using Microsoft.Extensions.DependencyInjection;
using Syncfusion.Blazor;

namespace CryptoDashboard.Presentation;

public static class DependencyInjection
{
    /// <summary>Registers what the UI needs from the component framework. The host calls this from its composition root.</summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSyncfusionBlazor();
        services.AddScoped<SettingsStore>();
        services.AddScoped<LanguageStore>();
        services.AddScoped<LanguageState>();
        services.AddScoped<ThemeStore>();
        services.AddScoped<CurrencyStore>();
        services.AddScoped<AnalyticsConsent>();
        services.AddScoped<PersonalData>();
        services.AddScoped<BrowserNotifications>();
        services.AddScoped<BrowserFiles>();

        // The page models hold the state of one visit to a page, so each visit gets a new one (see PageModels).
        services.AddTransient<PortfolioPageModel>();
        services.AddTransient<SimulatorPageModel>();
        services.AddTransient<SettingsPageModel>();
        services.AddSingleton(new FeatureFlags());
        return services;
    }
}
