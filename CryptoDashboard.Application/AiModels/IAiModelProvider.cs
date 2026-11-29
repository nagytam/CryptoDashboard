namespace CryptoDashboard.Application.AiModels;

/// <summary>
/// Port: one AI model that the assistant can answer with. The status page and the assistant depend only on
/// this contract; each model (Gemini Nano, a future local model, ...) implements it in the infrastructure layer
/// and is registered there. Models decide their own activation steps; the checklist rule is shared (see
/// <see cref="ActivationChecklist"/>).
/// </summary>
public interface IAiModelProvider
{
    /// <summary>Stable identifier, e.g. "gemini-nano".</summary>
    string Id { get; }

    /// <summary>Display name, e.g. "Gemini Nano".</summary>
    string Name { get; }

    /// <summary>One line on where the model runs, e.g. "Gemini Nano, in this browser".</summary>
    string Description { get; }

    /// <summary>True when the model runs inside the user's browser.</summary>
    bool RunsInBrowser { get; }

    /// <summary>Reads the model's state, facts and activation checklist. Never throws.</summary>
    Task<AiModelStatus> GetStatusAsync();

    /// <summary>Sends a short prompt to prove the model loads and answers. Never throws.</summary>
    Task<AiModelTest> TestAsync();

    /// <summary>Fetches the model if it is not present yet. Reports progress as a fraction from 0 to 1.</summary>
    Task DownloadAsync(Func<double, Task> onProgress);
}
