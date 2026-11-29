using CryptoDashboard.Application.AiModels;
using CryptoDashboard.Application.Assistant;

namespace CryptoDashboard.Infrastructure.AiModels.GeminiNano;

/// <summary>
/// Gemini Nano as an <see cref="IAiModelProvider"/>: translates Chrome's Prompt API report into the generic
/// status, facts and activation checklist. Nothing here is shown as Gemini-specific; the status page only
/// sees the contract.
/// </summary>
public sealed class GeminiNanoAiModel(IGeminiNanoBrowser browser) : IAiModelProvider
{
    public string Id => "gemini-nano";

    public string Name => "Gemini Nano";

    public string Description => "Gemini Nano, in this browser";

    public bool RunsInBrowser => true;

    public async Task<AiModelStatus> GetStatusAsync()
    {
        var diagnostics = await browser.GetDiagnosticsAsync();
        var availability = ToAvailability(diagnostics.Availability);

        var errors = new[] { diagnostics.BridgeError, diagnostics.AvailabilityError, diagnostics.ParamsError }
            .OfType<string>()
            .Select(error => $"Browser reported: {error}")
            .ToList();

        var steps = ActivationChecklist.Resolve(
            [
                new ActivationStep(
                    "browser",
                    "Use desktop Chrome",
                    "The built-in model is available only in desktop Chrome. Check the version at chrome://version and update it under Chrome's menu, Help, About Google Chrome.",
                    Completed: diagnostics.ChromeVersion is not null && !diagnostics.Mobile),
                new ActivationStep(
                    "secure-context",
                    "Open the dashboard in a secure context",
                    "Use HTTPS or http://localhost. Chrome gives the Prompt API only in a secure context.",
                    Completed: diagnostics.SecureContext),
                new ActivationStep(
                    "flags",
                    "Enable the Prompt API flag",
                    "Open chrome://flags/#prompt-api-for-gemini-nano and set it to Enabled. If the model stays unavailable, also try chrome://flags/#optimization-guide-on-device-model (Enabled BypassPerfRequirement). Relaunch Chrome after changing a flag. Flag names change between versions, so search the flags page if one is missing.",
                    Completed: diagnostics.PromptApi),
                new ActivationStep(
                    "hardware",
                    "Meet the hardware and disk requirements",
                    "Chrome needs several gigabytes of free space on the profile's drive (about 22 GB per Chrome's documentation), and either a GPU with more than 4 GB of video memory or a CPU with at least 4 cores and 16 GB of RAM. Chrome reports the model as unavailable on devices that cannot run it.",
                    Completed: availability is not AiModelAvailability.Unavailable),
                new ActivationStep(
                    "download",
                    "Download the model",
                    "Open chrome://components, find Optimization Guide On Device Model and choose Check for update, then press Download Gemini Nano on this page. Chrome needs that click to start the download. The step completes when the model is available.",
                    Completed: availability is AiModelAvailability.Available),
            ],
            modelReady: availability is AiModelAvailability.Available);

        return new AiModelStatus(
            availability,
            Summarize(diagnostics, availability),
            Facts(diagnostics),
            steps,
            errors);
    }

    public async Task<AiModelTest> TestAsync()
    {
        var result = await browser.TestPromptAsync();
        return new AiModelTest(result.Ok, result.Reply, result.Milliseconds, result.Error);
    }

    public Task DownloadAsync(Func<double, Task> onProgress) => browser.DownloadAsync(onProgress);

    private static AiModelAvailability ToAvailability(string? chromeValue) => chromeValue switch
    {
        "available" => AiModelAvailability.Available,
        "downloadable" => AiModelAvailability.Downloadable,
        "downloading" => AiModelAvailability.Downloading,
        _ => AiModelAvailability.Unavailable,
    };

    private static string Summarize(BrowserModelDiagnostics diagnostics, AiModelAvailability availability) => availability switch
    {
        AiModelAvailability.Available => "Ready. The assistant answers with this model.",
        AiModelAvailability.Downloadable => "Supported on this device, but not downloaded yet.",
        AiModelAvailability.Downloading => "Chrome is downloading the model. Check again later.",
        // Chrome hides the Prompt API on insecure pages too, so the secure-context fix comes first.
        _ when !diagnostics.SecureContext => "This page is not a secure context. Open it over HTTPS or as http://localhost.",
        _ when !diagnostics.PromptApi => "This browser has no Prompt API. Use desktop Chrome.",
        _ => "Chrome reports the model as unavailable on this device. Follow the checklist.",
    };

    private static IReadOnlyList<AiModelFact> Facts(BrowserModelDiagnostics diagnostics)
    {
        var facts = new List<AiModelFact>
        {
            new("Browser", diagnostics.ChromeVersion is null ? "Not Chrome" : $"Chrome {diagnostics.ChromeVersion}"),
            new("Platform", diagnostics.Platform + (diagnostics.Mobile ? " (mobile)" : "")),
            new("Secure context", YesNo(diagnostics.SecureContext) + (diagnostics.Origin is null ? "" : $" ({diagnostics.Origin})")),
            new("Prompt API", YesNo(diagnostics.PromptApi)),
            new("Model state reported by Chrome", diagnostics.Availability ?? "n/a"),
            new("WebGPU", YesNo(diagnostics.WebGpu)),
            new("CPU threads", diagnostics.CpuThreads?.ToString() ?? "unknown"),
            new("Device memory", diagnostics.DeviceMemoryGb is { } gb ? $"{gb} GB (rounded by the browser)" : "unknown"),
        };

        if (diagnostics.Params is { } parameters)
        {
            facts.Add(new AiModelFact(
                "Sampling defaults",
                $"topK {parameters.DefaultTopK} (max {parameters.MaxTopK}), temperature {parameters.DefaultTemperature} (max {parameters.MaxTemperature})"));
        }

        return facts;
    }

    private static string YesNo(bool value) => value ? "yes" : "no";
}
