namespace CryptoDashboard.Application.Assistant;

/// <summary>Port: the browser-only checks and downloads behind the Gemini Nano status page.</summary>
public interface IGeminiNanoBrowser
{
    /// <summary>Probes the browser and the Prompt API. Never throws.</summary>
    Task<BrowserModelDiagnostics> GetDiagnosticsAsync();

    /// <summary>Sends a one-word prompt to prove that the model loads and answers. Never throws.</summary>
    Task<BrowserModelTest> TestPromptAsync();

    /// <summary>Downloads the model if needed. Must be called from a click handler.</summary>
    Task DownloadAsync(Func<double, Task> onProgress);
}
