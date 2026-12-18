using CryptoDashboard.Application.AiModels;

namespace CryptoDashboard.Application.Assistant;

/// <summary>
/// Port: the browser model's boot, stop and checks. Implemented by the JavaScript bridge (browser-model.js) and consumed
/// by <c>GeminiNanoAiModel</c> and the AI model page. The model is booted before it answers, so the first question does
/// not have to load it.
/// </summary>
public interface IGeminiNanoBrowser
{
    /// <summary>The <see cref="BrowserModelCatalog"/> id the next boot loads. The AI model page sets it.</summary>
    string SelectedModelId { get; set; }

    /// <summary>The catalog id of the model booted now, or null when none is loaded.</summary>
    string? BootedModelId { get; }

    /// <summary>Probes the browser and the Prompt API. Never throws.</summary>
    Task<BrowserModelDiagnostics> GetDiagnosticsAsync();

    /// <summary>
    /// Boots a catalog model: loads it, reporting the download as a fraction from 0 to 1 and a status text. The model
    /// booted before is unloaded. Booting Gemini Nano must start from a click when Chrome still has to download it.
    /// </summary>
    Task BootAsync(string modelId, Func<double, string, Task> onProgress);

    /// <summary>Interrupts a running answer and unloads the booted model. Safe to call when nothing is booted.</summary>
    Task StopAsync();

    /// <summary>Boots the default model for the status page's download. Reports the fraction from 0 to 1.</summary>
    Task DownloadAsync(Func<double, Task> onProgress);

    /// <summary>Boots the model if needed and sends a one-word prompt to prove that it answers. Never throws.</summary>
    Task<BrowserModelTest> TestPromptAsync();
}
