using CryptoDashboard;
using CryptoDashboard.Application;
using CryptoDashboard.Infrastructure;
using CryptoDashboard.Localization;
using CryptoDashboard.Presentation;
using TNagy.Blazor.BrowserAI;
using CryptoDashboard.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Serilog;
using Serilog.Events;
using Syncfusion.Licensing;

// Composition root: the only place that knows every layer. It wires the adapters of the infrastructure
// layer to the ports of the application layer, and hosts the presentation layer's components.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Logging: Serilog writes to the browser's developer console. The minimum level comes from "Serilog:MinimumLevel" in
// wwwroot/appsettings.json. The level is read in code, not through Serilog.Settings.Configuration, because that
// package loads sinks by reflection, which trimming of the WebAssembly build can break.
var minimumLevel = Enum.TryParse<LogEventLevel>(builder.Configuration["Serilog:MinimumLevel"], true, out var configuredLevel)
    ? configuredLevel
    : LogEventLevel.Information;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Is(minimumLevel)
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .WriteTo.Console()
    .CreateLogger();

// Replace the default console provider, so every ILogger<T> goes through Serilog.
builder.Logging.ClearProviders();
builder.Logging.AddSerilog(Log.Logger, dispose: false);

// Syncfusion community license key, set in wwwroot/appsettings.json ("Syncfusion:LicenseKey").
// Without a key the charts still render, but Syncfusion shows its license banner.
var syncfusionLicenseKey = builder.Configuration["Syncfusion:LicenseKey"];
if (!string.IsNullOrWhiteSpace(syncfusionLicenseKey))
{
    SyncfusionLicenseProvider.RegisterLicense(syncfusionLicenseKey);
}

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// The AI interface is the TNagy.Blazor.BrowserAI package: models run in this browser, or on an OpenAI-compatible endpoint.
// Its default catalog and memory policy are used as they are; the price assistant's tools are offered to it by the chat panel.
builder.Services.AddBrowserModels();

builder.Services
    .AddApplication()
    .AddInfrastructure();

builder.Services.AddPresentation();

var host = builder.Build();

// The language applied before the first page renders. The language the visitor chose wins. Without a choice, the first
// browser language the app supports is used, and English when none is.
using (var scope = host.Services.CreateScope())
{
    var language = await scope.ServiceProvider.GetRequiredService<LanguageStore>().LoadStoredAsync();

    try
    {
        var js = scope.ServiceProvider.GetRequiredService<IJSRuntime>();
        await using var languageModule = await js.InvokeAsync<IJSObjectReference>("import", "./js/language.js");
        language ??= Languages.FromBrowserLanguages(await languageModule.InvokeAsync<string[]>("browserLanguages"));
        language = Languages.Normalize(language);
        await languageModule.InvokeVoidAsync("setDocumentLanguage", language);
    }
    catch (JSException)
    {
        // The texts are translated either way; only the document's lang attribute is left as it is.
    }

    Languages.Apply(Languages.Normalize(language));
}

await host.RunAsync();
