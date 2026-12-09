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
        services.AddSingleton(new FeatureFlags());
        return services;
    }
}
