using System.Globalization;
using CryptoDashboard.Application.AiModels;
using CryptoDashboard.Infrastructure.Assistant;
using Microsoft.Extensions.Configuration;

namespace CryptoDashboard.Configuration;

/// <summary>Binds the "GeminiNano" section of appsettings.json. Kept here so the infrastructure layer does not depend on configuration.</summary>
public static class GeminiNanoConfiguration
{
    public static GeminiNanoSettings Read(IConfiguration configuration)
    {
        var section = configuration.GetSection("GeminiNano");
        var defaults = new GeminiNanoSettings();

        return new GeminiNanoSettings
        {
            Transport = Enum.TryParse<GeminiNanoTransport>(section["Transport"], ignoreCase: true, out var transport)
                ? transport
                : defaults.Transport,
            Endpoint = section["Endpoint"] is { Length: > 0 } endpoint ? endpoint : defaults.Endpoint,
            ApiKey = section["ApiKey"] ?? defaults.ApiKey,
            Model = section["Model"] is { Length: > 0 } model ? model : defaults.Model,
            BrowserModel = BrowserModelCatalog.Find(section["BrowserModel"])?.Id ?? defaults.BrowserModel,
            Temperature = double.TryParse(section["Temperature"], NumberStyles.Float, CultureInfo.InvariantCulture, out var temperature)
                ? temperature
                : defaults.Temperature,
            MaxToolRounds = int.TryParse(section["MaxToolRounds"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var rounds) && rounds > 0
                ? rounds
                : defaults.MaxToolRounds,
        };
    }
}
