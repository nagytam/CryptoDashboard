using CryptoDashboard;
using CryptoDashboard.Application;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Configuration;
using CryptoDashboard.Infrastructure;
using CryptoDashboard.Presentation;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Syncfusion.Licensing;

// Composition root: the only place that knows every layer. It wires the adapters of the infrastructure
// layer to the ports of the application layer, and hosts the presentation layer's components.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Syncfusion community license key, set in wwwroot/appsettings.json ("Syncfusion:LicenseKey").
// Without a key the charts still render, but Syncfusion shows its license banner.
var syncfusionLicenseKey = builder.Configuration["Syncfusion:LicenseKey"];
if (!string.IsNullOrWhiteSpace(syncfusionLicenseKey))
{
    SyncfusionLicenseProvider.RegisterLicense(syncfusionLicenseKey);
}

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// The assistant: Gemini Nano behind an OpenAI-compatible endpoint, with tools over the price history.
var geminiNano = GeminiNanoConfiguration.Read(builder.Configuration);
builder.Services
    .AddApplication(new AssistantOptions { MaxToolRounds = geminiNano.MaxToolRounds })
    .AddInfrastructure(geminiNano);

builder.Services.AddPresentation();

await builder.Build().RunAsync();
