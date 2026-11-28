namespace CryptoDashboard.Assistant;

/// <summary>
/// One chat completion: messages and tools in, the model's next message out. Implemented by the
/// HTTP OpenAI-compatible client and by the in-browser Gemini Nano client, so the tool loop does not
/// depend on which one answers.
/// </summary>
public interface IChatCompletionClient
{
    Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default);
}
