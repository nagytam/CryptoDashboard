namespace CryptoDashboard.Application.Assistant;

/// <summary>One message of a conversation with the model, in the provider-neutral shape the application works with.</summary>
public sealed record ChatMessage(string Role, string? Content, IReadOnlyList<ToolCall>? ToolCalls = null, string? ToolCallId = null)
{
    public static ChatMessage System(string text) => new("system", text);

    public static ChatMessage User(string text) => new("user", text);

    public static ChatMessage ToolResult(string callId, string text) => new("tool", text, null, callId);
}

/// <summary>A tool the model asked the application to run.</summary>
public sealed record ToolCall(string Id, ToolCallFunction Function);

/// <summary>A function the model wants run. <c>Arguments</c> is a JSON object as text, written by the model.</summary>
public sealed record ToolCallFunction(string Name, string Arguments);

/// <summary>A tool offered to the model: what it is called, what it does, and the arguments it takes.</summary>
public sealed record ToolDefinition(string Name, string Description, IReadOnlyList<AiToolParameter> Parameters);
