namespace CryptoDashboard.Application.AiModels;

/// <summary>The browser runtimes a model can run on. Each has its own loader in browser-model.js.</summary>
public static class BrowserModelRuntimes
{
    /// <summary>Chrome's built-in model, Gemini Nano, through the Prompt API (the LanguageModel global). Runs on the page.</summary>
    public const string PromptApi = "prompt-api";

    /// <summary>MLC's WebLLM engine, which runs prebuilt models on WebGPU. Runs in a dedicated worker.</summary>
    public const string WebLlm = "webllm";

    /// <summary>Hugging Face's Transformers.js, which runs ONNX models on WebGPU, or on the CPU when there is no GPU adapter. Runs in a worker.</summary>
    public const string Transformers = "transformers";

    public static string NameOf(string runtime) => runtime switch
    {
        PromptApi => "Chrome built-in model (Prompt API)",
        WebLlm => "WebLLM",
        Transformers => "Transformers.js",
        _ => runtime,
    };
}

/// <summary>A model the visitor can boot in this browser. <see cref="Id"/> is the model id the runtime loads.</summary>
public sealed record BrowserModelOption(string Id, string Name, string Runtime, string Detail);

/// <summary>
/// The models that can answer inside the browser. The default is Gemini Nano, which Chrome provides; the others are
/// downloaded from their hosts the first time they boot. The list is the choice the AI model page offers.
/// </summary>
public static class BrowserModelCatalog
{
    /// <summary>The model booted when the settings name none, and the one the status page reports on.</summary>
    public const string DefaultId = "gemini-nano";

    public static readonly IReadOnlyList<BrowserModelOption> All =
    [
        new(DefaultId, "Gemini Nano", BrowserModelRuntimes.PromptApi, "Built into desktop Chrome. Chrome downloads it once, on a click."),
        new("Qwen2.5-0.5B-Instruct-q4f16_1-MLC", "Qwen 2.5 0.5B", BrowserModelRuntimes.WebLlm, "Small and quick. Needs WebGPU; runs in a worker."),
        new("Llama-3.2-1B-Instruct-q4f16_1-MLC", "Llama 3.2 1B", BrowserModelRuntimes.WebLlm, "Larger than Qwen 2.5 0.5B. Needs WebGPU; runs in a worker."),
        new("onnx-community/Qwen3-0.6B-ONNX", "Qwen 3 0.6B", BrowserModelRuntimes.Transformers, "Runs on WebGPU, or on the CPU when the browser has no GPU adapter. Runs in a worker."),
    ];

    /// <summary>The option with this id, or null when the catalog has none.</summary>
    public static BrowserModelOption? Find(string? id) =>
        id is null ? null : All.FirstOrDefault(option => string.Equals(option.Id, id, StringComparison.Ordinal));
}
