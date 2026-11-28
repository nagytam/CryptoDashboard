using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace CryptoDashboard.Assistant;

/// <summary>Which model answers: Gemini Nano inside this browser, or an HTTP OpenAI-compatible endpoint.</summary>
public enum GeminiNanoTransport
{
    Browser,
    Http,
}

/// <summary>
/// Where the assistant sends its questions: an OpenAI-compatible chat endpoint serving Gemini Nano.
/// Bound from the "GeminiNano" section of wwwroot/appsettings.json.
/// </summary>
/// <remarks>
/// This runs in the browser, so the settings are public. Do not put a secret API key here; use a
/// local endpoint that needs none.
/// </remarks>
public sealed record GeminiNanoOptions
{
    /// <summary>
    /// <see cref="GeminiNanoTransport.Browser"/> runs Gemini Nano through Chrome's built-in Prompt API;
    /// <see cref="GeminiNanoTransport.Http"/> uses <see cref="Endpoint"/>.
    /// </summary>
    public GeminiNanoTransport Transport { get; init; } = GeminiNanoTransport.Browser;

    /// <summary>Base address of the OpenAI-compatible API when <see cref="Transport"/> is Http, e.g. http://localhost:8080/v1.</summary>
    public string Endpoint { get; init; } = "http://localhost:8080/v1";

    /// <summary>Sent as a bearer token when not empty.</summary>
    public string ApiKey { get; init; } = "";

    /// <summary>Model name the endpoint expects.</summary>
    public string Model { get; init; } = "gemini-nano";

    public double Temperature { get; init; } = 0.2;

    /// <summary>How many rounds of tool calls one question may take before the assistant gives up.</summary>
    public int MaxToolRounds { get; init; } = 5;

    public static GeminiNanoOptions From(IConfiguration configuration)
    {
        var section = configuration.GetSection("GeminiNano");
        var defaults = new GeminiNanoOptions();

        return new GeminiNanoOptions
        {
            Transport = Enum.TryParse<GeminiNanoTransport>(section["Transport"], ignoreCase: true, out var transport)
                ? transport
                : defaults.Transport,
            Endpoint = section["Endpoint"] is { Length: > 0 } endpoint ? endpoint : defaults.Endpoint,
            ApiKey = section["ApiKey"] ?? defaults.ApiKey,
            Model = section["Model"] is { Length: > 0 } model ? model : defaults.Model,
            Temperature = double.TryParse(section["Temperature"], NumberStyles.Float, CultureInfo.InvariantCulture, out var temperature)
                ? temperature
                : defaults.Temperature,
            MaxToolRounds = int.TryParse(section["MaxToolRounds"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var rounds) && rounds > 0
                ? rounds
                : defaults.MaxToolRounds,
        };
    }
}
