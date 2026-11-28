namespace CryptoDashboard.Application.Assistant;

/// <summary>
/// Port: one chat completion. Messages and tools in, the model's next message out. Implemented by the
/// HTTP OpenAI-compatible client and by the in-browser Gemini Nano client, so the tool loop does not
/// depend on which one answers.
/// </summary>
public interface IChatCompletionClient
{
    /// <summary>What answers the questions, for display, e.g. "Gemini Nano, in this browser".</summary>
    string Description { get; }

    /// <summary>True when the model runs inside the user's browser.</summary>
    bool RunsInBrowser { get; }

    /// <summary>"available" when the model can answer now. Other words describe why it cannot.</summary>
    Task<string> GetAvailabilityAsync();

    Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default);
}
