namespace CryptoDashboard.Application.Assistant;

/// <summary>What the browser reports about Gemini Nano. Read by <see cref="IGeminiNanoBrowser"/> and mapped to an <see cref="AiModels.AiModelStatus"/>.</summary>
public sealed class BrowserModelDiagnostics
{
    public bool SecureContext { get; init; }
    public string? Origin { get; init; }
    public string? UserAgent { get; init; }
    public string? ChromeVersion { get; init; }
    public string? Platform { get; init; }
    public bool Mobile { get; init; }

    /// <summary>True when the Prompt API (the LanguageModel global) exists in this browser.</summary>
    public bool PromptApi { get; init; }

    public bool WebGpu { get; init; }
    public int? CpuThreads { get; init; }
    public double? DeviceMemoryGb { get; init; }

    /// <summary>"unavailable", "downloadable", "downloading" or "available", or null when not asked.</summary>
    public string? Availability { get; init; }
    public string? AvailabilityError { get; init; }

    public ModelParams? Params { get; init; }
    public string? ParamsError { get; init; }

    /// <summary>Set when the JavaScript bridge itself could not be loaded.</summary>
    public string? BridgeError { get; init; }

    public sealed class ModelParams
    {
        public double? DefaultTopK { get; init; }
        public double? MaxTopK { get; init; }
        public double? DefaultTemperature { get; init; }
        public double? MaxTemperature { get; init; }
    }
}

/// <summary>The outcome of the one-word test prompt, as the JavaScript bridge reports it.</summary>
public sealed class BrowserModelTest
{
    public bool Ok { get; init; }
    public string? Reply { get; init; }
    public double Milliseconds { get; init; }
    public string? Error { get; init; }
}
