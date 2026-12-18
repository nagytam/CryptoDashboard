namespace CryptoDashboard.Infrastructure.Assistant;

/// <summary>Which model answers: Gemini Nano inside this browser, or an HTTP OpenAI-compatible endpoint.</summary>
public enum GeminiNanoTransport
{
    Browser,
    Http,
}

/// <summary>
/// Where the assistant sends its questions: an OpenAI-compatible chat endpoint serving Gemini Nano.
/// The composition root binds it from the "GeminiNano" section of wwwroot/appsettings.json.
/// </summary>
/// <remarks>
/// This runs in the browser, so the settings are public. Do not put a secret API key here; use a
/// local endpoint that needs none.
/// </remarks>
public sealed record GeminiNanoSettings
{
    /// <summary>
    /// <see cref="GeminiNanoTransport.Browser"/> runs Gemini Nano through Chrome's built-in Prompt API;
    /// <see cref="GeminiNanoTransport.Http"/> uses <see cref="Endpoint"/>.
    /// </summary>
    public GeminiNanoTransport Transport { get; init; } = GeminiNanoTransport.Browser;

    /// <summary>Base address of the OpenAI-compatible API when <see cref="Transport"/> is Http, e.g. http://localhost:8080/v1.</summary>
    public string Endpoint { get; init; } = "http://localhost:8080/v1";

    /// <summary>
    /// Sent as a bearer token when not empty. The client runs in the browser, so this value is public: never set it in
    /// wwwroot/appsettings.json, which is published with the site.
    /// </summary>
    public string ApiKey { get; init; } = "";

    /// <summary>Model name the endpoint expects.</summary>
    public string Model { get; init; } = "gemini-nano";

    /// <summary>
    /// The <see cref="CryptoDashboard.Application.AiModels.BrowserModelCatalog"/> model booted in this browser when the
    /// visitor has not chosen one: Gemini Nano, or a WebLLM or Transformers.js model that runs in a worker.
    /// </summary>
    public string BrowserModel { get; init; } = CryptoDashboard.Application.AiModels.BrowserModelCatalog.DefaultId;

    public double Temperature { get; init; } = 0.2;

    /// <summary>How many rounds of tool calls one question may take before the assistant gives up.</summary>
    public int MaxToolRounds { get; init; } = 5;
}
