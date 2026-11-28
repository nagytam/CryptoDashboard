using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Syncfusion.Blazor;
using Syncfusion.Licensing;
using CryptoDashboard;
using CryptoDashboard.Assistant;
using CryptoDashboard.Services;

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
builder.Services.AddSingleton<PriceHistoryService>();

// The assistant: Gemini Nano behind an OpenAI-compatible endpoint, with tools over the price history.
var geminiNano = GeminiNanoOptions.From(builder.Configuration);
builder.Services.AddSingleton(geminiNano);
builder.Services.AddSingleton<BrowserGeminiNanoClient>();
builder.Services.AddSingleton<OpenAiChatClient>(_ => new OpenAiChatClient(new HttpClient(), geminiNano));
builder.Services.AddSingleton<IChatCompletionClient>(services => geminiNano.Transport == GeminiNanoTransport.Browser
    ? services.GetRequiredService<BrowserGeminiNanoClient>()
    : services.GetRequiredService<OpenAiChatClient>());
builder.Services.AddSingleton<IAiTool, ListCoinsTool>();
builder.Services.AddSingleton<IAiTool, GetLatestPriceTool>();
builder.Services.AddSingleton<IAiTool, GetPriceChangeTool>();
builder.Services.AddSingleton<IAiTool, GetPriceRangeTool>();
builder.Services.AddSingleton<AssistantService>();

builder.Services.AddSyncfusionBlazor();

await builder.Build().RunAsync();
